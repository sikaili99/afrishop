using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Afrishop.Payments.Gateways;
using Grand.Business.Core.Interfaces.Common.Configuration;
using Microsoft.Extensions.Logging;

namespace Payments.Lenco;

/// <summary>
///     Lenco (lenco.co) collections: mobile money by API (a PIN prompt on the buyer's phone) and cards through
///     Lenco's checkout popup. Webhooks are verified with HMAC-SHA512 keyed by SHA-256(secret key).
/// </summary>
public class LencoGateway : IPaymentGateway
{
    private readonly IGatewayHttpClient _http;
    private readonly ILogger<LencoGateway> _logger;
    private readonly ISettingService _settingService;

    public LencoGateway(ISettingService settingService, IGatewayHttpClient http, ILogger<LencoGateway> logger)
    {
        _settingService = settingService;
        _http = http;
        _logger = logger;
    }

    public string SystemName => LencoDefaults.ProviderSystemName;
    public string DisplayName => "Lenco";
    public bool SupportsRefund => false;

    public async Task<IReadOnlyList<PaymentChannelOption>> GetChannels(string? storeId, string currencyCode,
        string? buyerCountryCode)
    {
        var settings = await Settings(storeId);
        var channels = new List<PaymentChannelOption>();
        if (string.IsNullOrWhiteSpace(settings.SecretKey))
            return channels;

        if (!ServesBuyer(settings, buyerCountryCode))
            return channels;

        if (settings.EnableMobileMoney &&
            LencoDefaults.Countries.TryGetValue(settings.Country, out var country) &&
            string.Equals(country.Currency, currencyCode, StringComparison.OrdinalIgnoreCase))
            channels.Add(new PaymentChannelOption(PaymentChannel.MobileMoney,
                country.Operators.Count == 1
                    ? country.Operators[0].Name
                    : $"Mobile money ({string.Join(", ", country.Operators.Select(o => o.Name))})",
                country.Operators, settings.Country.ToLowerInvariant()));

        if (settings.EnableCard && !string.IsNullOrWhiteSpace(settings.PublicKey) &&
            LencoDefaults.CardCurrencies.Contains(currencyCode))
            channels.Add(new PaymentChannelOption(PaymentChannel.Card, "Debit or credit card (Visa, Mastercard)"));

        return channels;
    }

    public async Task<GatewayInitiationResult> Initiate(GatewayPaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        var settings = await Settings(request.StoreId);
        if (string.IsNullOrWhiteSpace(settings.SecretKey))
            return GatewayInitiationResult.Fail("This payment method is not set up yet.");

        if (request.Channel == PaymentChannel.Card)
            return GatewayInitiationResult.OpenWidget(new ClientWidget(
                settings.IsLive ? LencoDefaults.LiveWidgetScript : LencoDefaults.SandboxWidgetScript,
                //onConfirmationPending: the card was charged and Lenco is confirming; the status check takes over
                "LencoPay.getPaid(Object.assign({}, options, { onSuccess: function () { done(); }, " +
                "onConfirmationPending: function () { done(); }, onClose: function () { closed(); } }));",
                new Dictionary<string, object?> {
                    ["key"] = settings.PublicKey,
                    ["reference"] = request.Reference,
                    ["amount"] = request.Amount,
                    ["currency"] = request.CurrencyCode.ToUpperInvariant(),
                    ["email"] = request.CustomerEmail,
                    ["channels"] = new[] { "card" },
                    ["customer"] = new Dictionary<string, object?> {
                        ["firstName"] = request.CustomerFirstName,
                        ["lastName"] = request.CustomerLastName
                    }
                }));

        if (request.Channel != PaymentChannel.MobileMoney)
            return GatewayInitiationResult.Fail("This payment option is not available.");

        var body = new Dictionary<string, object?> {
            ["amount"] = request.Amount,
            ["reference"] = request.Reference,
            ["phone"] = request.Phone,
            ["operator"] = request.Operator,
            ["country"] = request.CountryCode ?? settings.Country,
            ["bearer"] = settings.FeeBearer == "customer" ? "customer" : "merchant"
        };

        GatewayHttpResponse response;
        try
        {
            response = await Call(settings, HttpMethod.Post, "/collections/mobile-money", body, cancellationToken);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(e, "Lenco: mobile money request {Reference} did not get an answer", request.Reference);
            //the prompt may still have been sent: wait for the status instead of failing outright
            return GatewayInitiationResult.Awaiting("Check your phone and approve the payment with your PIN.");
        }

        var data = Data(response.Body);
        if (!response.IsSuccess || data == null)
        {
            _logger.LogWarning("Lenco: mobile money request {Reference} refused ({StatusCode})", request.Reference,
                (int)response.StatusCode);
            return GatewayInitiationResult.Fail(SafeReason(Message(response.Body)) ??
                                                "The payment could not be started. Check the number and try again.");
        }

        var status = MapStatus(Str(data.Value, "status"));
        return status == GatewayPaymentStatus.Failed
            ? GatewayInitiationResult.Fail(SafeReason(Str(data.Value, "reasonForFailure")) ?? "The payment was declined.")
            : GatewayInitiationResult.Awaiting("Check your phone and approve the payment with your PIN.",
                Str(data.Value, "lencoReference") ?? Str(data.Value, "id"), status);
    }

    public async Task<GatewayStatusResult> SubmitOtp(string? storeId, string reference, string otp,
        CancellationToken cancellationToken = default)
    {
        var settings = await Settings(storeId);
        try
        {
            var response = await Call(settings, HttpMethod.Post, "/collections/mobile-money/submit-otp",
                new Dictionary<string, object?> { ["reference"] = reference, ["otp"] = otp }, cancellationToken);
            if (!response.IsSuccess)
                return new GatewayStatusResult {
                    Status = GatewayPaymentStatus.OtpRequired,
                    FailureReason = "That code was not accepted. Check it and try again."
                };
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            return GatewayStatusResult.Unreachable("The code could not be sent.");
        }

        return await GetStatus(storeId, reference, cancellationToken);
    }

    public async Task<GatewayStatusResult> GetStatus(string? storeId, string reference,
        CancellationToken cancellationToken = default)
    {
        var settings = await Settings(storeId);
        if (string.IsNullOrWhiteSpace(settings.SecretKey))
            return GatewayStatusResult.Unreachable("Lenco is not configured");

        GatewayHttpResponse response;
        try
        {
            response = await Call(settings, HttpMethod.Get, "/collections/status/" + Uri.EscapeDataString(reference),
                null, cancellationToken);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            return GatewayStatusResult.Unreachable("Lenco did not answer");
        }

        if (response.StatusCode == HttpStatusCode.NotFound ||
            (Message(response.Body)?.Contains("not found", StringComparison.OrdinalIgnoreCase) ?? false))
            return new GatewayStatusResult { Status = GatewayPaymentStatus.NotFound };

        var data = Data(response.Body);
        if (!response.IsSuccess || data == null)
        {
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                _logger.LogError("Lenco refused the API key ({StatusCode}); check the plugin settings",
                    (int)response.StatusCode);
            return GatewayStatusResult.Unreachable($"Lenco answered {(int)response.StatusCode}");
        }

        var status = MapStatus(Str(data.Value, "status"));
        return new GatewayStatusResult {
            Status = status,
            Amount = Num(data.Value, "amount"),
            CurrencyCode = Str(data.Value, "currency"),
            ProviderReference = Str(data.Value, "lencoReference") ?? Str(data.Value, "id"),
            FailureReason = status == GatewayPaymentStatus.Failed
                ? SafeReason(Str(data.Value, "reasonForFailure")) ?? "The payment was declined."
                : null
        };
    }

    public async Task<GatewayWebhookResult> ParseWebhook(GatewayWebhookRequest request,
        CancellationToken cancellationToken = default)
    {
        var settings = await Settings(request.StoreId);
        var signature = request.Header(LencoDefaults.SignatureHeader);
        if (string.IsNullOrWhiteSpace(settings.SecretKey) || string.IsNullOrWhiteSpace(signature) ||
            !SignatureIsValid(settings.SecretKey, request.RawBody, signature))
            return GatewayWebhookResult.Invalid();

        try
        {
            using var json = JsonDocument.Parse(request.RawBody);
            var root = json.RootElement;
            var eventName = Str(root, "event") ?? string.Empty;
            //transaction.* and transfer.* are account notifications with no collection reference
            if (!eventName.StartsWith("collection.", StringComparison.OrdinalIgnoreCase))
                return GatewayWebhookResult.Ignored();

            var reference = root.TryGetProperty("data", out var data) ? Str(data, "reference") : null;
            return string.IsNullOrEmpty(reference)
                ? GatewayWebhookResult.Ignored()
                : GatewayWebhookResult.ForPayment(reference);
        }
        catch (JsonException)
        {
            return GatewayWebhookResult.Ignored();
        }
    }

    public Task<GatewayRefundResult> Refund(string? storeId, string reference, double? amount, string currencyCode,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(GatewayRefundResult.Fail("Lenco refunds are made in the Lenco dashboard."));

    internal static bool ServesBuyer(LencoPaymentSettings settings, string? buyerCountryCode) =>
        !string.IsNullOrEmpty(buyerCountryCode) &&
        string.Equals(buyerCountryCode, settings.Country, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     X-Lenco-Signature: hex HMAC-SHA512 of the raw body, keyed by the hex SHA-256 of the secret key.
    /// </summary>
    internal static bool SignatureIsValid(string secretKey, byte[] rawBody, string signature)
    {
        var key = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secretKey)));
        var expected = HMACSHA512.HashData(Encoding.UTF8.GetBytes(key), rawBody);
        byte[] given;
        try
        {
            given = Convert.FromHexString(signature.Trim());
        }
        catch (FormatException)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(expected, given);
    }

    internal static GatewayPaymentStatus MapStatus(string? status) => status?.Trim().ToLowerInvariant() switch {
        "successful" or "success" or "settled" or "completed" => GatewayPaymentStatus.Successful,
        "failed" or "declined" or "cancelled" or "canceled" or "rejected" or "reversed" => GatewayPaymentStatus.Failed,
        "otp-required" => GatewayPaymentStatus.OtpRequired,
        _ => GatewayPaymentStatus.Pending //pending, pay-offline (waiting for the PIN), processing
    };

    /// <summary>
    ///     A failure reason safe to show the buyer. Lenco's raw messages can carry the account holder's name, so only
    ///     known causes are translated and everything else becomes a generic message.
    /// </summary>
    internal static string? SafeReason(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var text = raw.ToLowerInvariant();
        if (text.Contains("insufficient")) return "There is not enough money in the mobile money account.";
        if (text.Contains("pin") || text.Contains("timeout") || text.Contains("timed out") || text.Contains("expired"))
            return "The payment prompt was not approved in time. Please try again.";
        if (text.Contains("limit")) return "The amount is above the account's transaction limit.";
        if (text.Contains("invalid") && (text.Contains("phone") || text.Contains("number") || text.Contains("msisdn")))
            return "That mobile money number is not valid.";
        if (text.Contains("declin") || text.Contains("reject") || text.Contains("cancel"))
            return "The payment was declined.";
        return null;
    }

    private Task<LencoPaymentSettings> Settings(string? storeId) =>
        _settingService.LoadSetting<LencoPaymentSettings>(storeId ?? string.Empty);

    private Task<GatewayHttpResponse> Call(LencoPaymentSettings settings, HttpMethod method, string path,
        object? body, CancellationToken cancellationToken)
    {
        var baseUrl = settings.IsLive ? LencoDefaults.LiveApiBase : LencoDefaults.SandboxApiBase;
        var request = new HttpRequestMessage(method, baseUrl + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.SecretKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (body != null)
            request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        return _http.Send(request, cancellationToken);
    }

    private static JsonElement? Data(string body)
    {
        try
        {
            using var json = JsonDocument.Parse(body);
            return json.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object
                ? data.Clone()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Message(string body)
    {
        try
        {
            using var json = JsonDocument.Parse(body);
            return Str(json.RootElement, "message");
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Str(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value)
            ? value.ValueKind switch {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Number => value.GetRawText(),
                _ => null
            }
            : null;

    /// <summary>
    ///     Lenco sends amounts as numbers or as strings like "350.00".
    /// </summary>
    internal static double? Num(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out var value)) return null;
        if (value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number)) return number;
        return value.ValueKind == JsonValueKind.String &&
               double.TryParse(value.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }
}
