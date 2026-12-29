using Grand.Web.Models.Common;

namespace Grand.Web.Extensions;

/// <summary>
///     An order with nothing to ship asks the buyer only for their name, e-mail and country; the form hides the
///     rest and saving it skips their validation
/// </summary>
public static class DigitalBillingAddressExtensions
{
    public static IReadOnlyList<string> FieldsNotAsked { get; } = [
        nameof(AddressModel.Company), nameof(AddressModel.Address1), nameof(AddressModel.Address2),
        nameof(AddressModel.City), nameof(AddressModel.StateProvinceId), nameof(AddressModel.ZipPostalCode),
        nameof(AddressModel.FaxNumber), nameof(AddressModel.PhoneNumber)
    ];

    public static void HideFieldsNotAsked(this AddressModel address)
    {
        address.CompanyEnabled = false;
        address.StreetAddressEnabled = false;
        address.StreetAddress2Enabled = false;
        address.CityEnabled = false;
        address.StateProvinceEnabled = false;
        address.ZipPostalCodeEnabled = false;
        address.FaxEnabled = false;
        address.PhoneRequired = false;
    }
}
