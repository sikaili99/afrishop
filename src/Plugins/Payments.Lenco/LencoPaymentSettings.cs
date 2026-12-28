using Grand.Domain.Configuration;

namespace Payments.Lenco;

public class LencoPaymentSettings : ISettings
{
    /// <summary>
    ///     "live" or "sandbox".
    /// </summary>
    public string Environment { get; set; } = "sandbox";

    /// <summary>
    ///     API secret key (server side only; also the webhook signing secret).
    /// </summary>
    public string? SecretKey { get; set; }

    /// <summary>
    ///     Public key for the card checkout popup.
    /// </summary>
    public string? PublicKey { get; set; }

    /// <summary>
    ///     Country for mobile money, e.g. "zm".
    /// </summary>
    public string Country { get; set; } = "zm";

    public bool EnableMobileMoney { get; set; } = true;
    public bool EnableCard { get; set; } = true;

    /// <summary>
    ///     Who pays Lenco's mobile money fee: "merchant" or "customer".
    /// </summary>
    public string FeeBearer { get; set; } = "merchant";

    public string? Description { get; set; }
    public int DisplayOrder { get; set; }

    public bool IsLive => string.Equals(Environment, "live", StringComparison.OrdinalIgnoreCase);
}
