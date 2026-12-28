using Grand.Infrastructure.ModelBinding;
using Grand.Infrastructure.Models;

namespace Payments.Lenco.Models;

public class ConfigurationModel : BaseModel
{
    public string? StoreScope { get; set; }

    [GrandResourceDisplayName("Plugins.Payments.Lenco.Fields.Environment")]
    public string Environment { get; set; } = "sandbox";

    /// <summary>
    ///     Never sent to the browser; left empty keeps the saved key.
    /// </summary>
    [GrandResourceDisplayName("Plugins.Payments.Lenco.Fields.SecretKey")]
    public string? SecretKey { get; set; }

    public bool HasSecretKey { get; set; }

    [GrandResourceDisplayName("Plugins.Payments.Lenco.Fields.PublicKey")]
    public string? PublicKey { get; set; }

    [GrandResourceDisplayName("Plugins.Payments.Lenco.Fields.Country")]
    public string Country { get; set; } = "zm";

    [GrandResourceDisplayName("Plugins.Payments.Lenco.Fields.EnableMobileMoney")]
    public bool EnableMobileMoney { get; set; }

    [GrandResourceDisplayName("Plugins.Payments.Lenco.Fields.EnableCard")]
    public bool EnableCard { get; set; }

    [GrandResourceDisplayName("Plugins.Payments.Lenco.Fields.FeeBearer")]
    public string FeeBearer { get; set; } = "merchant";

    [GrandResourceDisplayName("Plugins.Payments.Lenco.Fields.Description")]
    public string? Description { get; set; }

    [GrandResourceDisplayName("Plugins.Payments.Lenco.Fields.DisplayOrder")]
    public int DisplayOrder { get; set; }
}
