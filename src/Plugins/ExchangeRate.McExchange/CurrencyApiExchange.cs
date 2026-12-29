using System.Globalization;
using System.Text.Json;

namespace ExchangeRate.McExchange;

/// <summary>
///     Daily rates against any base currency from the free, public-domain currency-api feed, which covers the
///     African currencies the central bank feeds leave out
/// </summary>
internal class CurrencyApiExchange : IRateProvider
{
    private readonly string _baseCode;
    private readonly IHttpClientFactory _httpClientFactory;

    public CurrencyApiExchange(IHttpClientFactory httpClientFactory, string baseCode)
    {
        _httpClientFactory = httpClientFactory;
        _baseCode = baseCode.ToLowerInvariant();
    }

    public async Task<IList<Grand.Domain.Directory.ExchangeRate>> GetCurrencyLiveRates(
        CancellationToken cancellationToken)
    {
        var httpClient = _httpClientFactory.CreateClient(Constant.DefaultHttpClientName);
        string body;
        try
        {
            body = await httpClient.GetStringAsync(string.Format(Constant.CurrencyApiUrl, _baseCode), cancellationToken);
        }
        catch (HttpRequestException)
        {
            body = await httpClient.GetStringAsync(string.Format(Constant.CurrencyApiFallbackUrl, _baseCode),
                cancellationToken);
        }

        return Parse(body, _baseCode);
    }

    internal static IList<Grand.Domain.Directory.ExchangeRate> Parse(string body, string baseCode)
    {
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        var updatedOn = root.TryGetProperty("date", out var date) &&
                        DateTime.TryParseExact(date.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                            DateTimeStyles.AdjustToUniversal, out var day)
            ? day
            : DateTime.UtcNow.Date;
        if (!root.TryGetProperty(baseCode.ToLowerInvariant(), out var rates) || rates.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException($"The rates response has no rates against {baseCode}");

        var result = new List<Grand.Domain.Directory.ExchangeRate>();
        foreach (var rate in rates.EnumerateObject())
        {
            if (rate.Value.ValueKind != JsonValueKind.Number || !rate.Value.TryGetDouble(out var value)) continue;
            result.Add(new Grand.Domain.Directory.ExchangeRate {
                CurrencyCode = rate.Name.ToUpperInvariant(),
                Rate = value,
                UpdatedOn = updatedOn
            });
        }

        return result;
    }
}
