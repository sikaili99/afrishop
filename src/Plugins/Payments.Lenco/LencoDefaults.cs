using Afrishop.Payments.Gateways;

namespace Payments.Lenco;

public static class LencoDefaults
{
    public const string ProviderSystemName = "Payments.Lenco";
    public const string FriendlyName = "Plugins.Payments.Lenco.FriendlyName";
    public const string ConfigurationUrl = "/Admin/Lenco/Configure";
    public const string PaymentInfoRoute = "Plugin.Payments.Lenco.PaymentInfo";

    public const string LiveApiBase = "https://api.lenco.co/access/v2";
    public const string SandboxApiBase = "https://sandbox.lenco.co/access/v2";
    public const string LiveWidgetScript = "https://pay.lenco.co/js/v1/inline.js";
    public const string SandboxWidgetScript = "https://pay.sandbox.lenco.co/js/v1/inline.js";

    /// <summary>
    ///     Header carrying the webhook's HMAC-SHA512 signature.
    /// </summary>
    public const string SignatureHeader = "X-Lenco-Signature";

    /// <summary>
    ///     Mobile money operators and the currency per country Lenco collects in.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, (string Currency, IReadOnlyList<MobileMoneyOperator> Operators)>
        Countries = new Dictionary<string, (string, IReadOnlyList<MobileMoneyOperator>)>(StringComparer.OrdinalIgnoreCase) {
            ["zm"] = ("ZMW", [
                //Zambian prefixes: Airtel 097/077, MTN 096/076 (Zamtel 095/075 is not offered by Lenco)
                new MobileMoneyOperator("airtel", "Airtel Money", @"^260(97|77)\d{7}$"),
                new MobileMoneyOperator("mtn", "MTN Mobile Money", @"^260(96|76)\d{7}$")
            ])
        };

    /// <summary>
    ///     Card currencies Lenco's checkout accepts.
    /// </summary>
    public static readonly IReadOnlySet<string> CardCurrencies =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ZMW", "USD" };
}
