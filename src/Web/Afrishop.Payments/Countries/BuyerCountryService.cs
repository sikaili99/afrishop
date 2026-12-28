using Grand.Business.Core.Interfaces.Common.Directory;
using Grand.Business.Core.Interfaces.Customers;
using Grand.Domain.Common;
using Grand.Domain.Customers;
using Grand.Domain.Directory;
using Grand.Infrastructure;
using Microsoft.AspNetCore.Http;

namespace Afrishop.Payments.Countries;

/// <summary>
///     The country a buyer pays from. It decides the payment methods offered at checkout (Lenco in Zambia, Stripe
///     cards elsewhere) and works for guests as well as registered customers.
/// </summary>
public interface IBuyerCountryService
{
    /// <summary>
    ///     The buyer's country: the one they chose (at sign-up or with the country selector), else the one their
    ///     connection comes from, else the store's default country. Null only when none of these is a published country.
    /// </summary>
    Task<Country?> GetCountry(Customer? customer);

    /// <summary>
    ///     Saves the buyer's choice. Returns false when the code is not a published country.
    /// </summary>
    Task<bool> SetCountry(Customer customer, string twoLetterIsoCode);
}

public class BuyerCountryService : IBuyerCountryService
{
    /// <summary>
    ///     Set by Cloudflare on every proxied request: ISO alpha-2, "XX" when unknown, "T1" for Tor.
    /// </summary>
    public const string CloudflareCountryHeader = "CF-IPCountry";

    private readonly IContextAccessor _contextAccessor;
    private readonly ICountryService _countryService;
    private readonly ICustomerService _customerService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public BuyerCountryService(
        ICountryService countryService,
        ICustomerService customerService,
        IContextAccessor contextAccessor,
        IHttpContextAccessor httpContextAccessor)
    {
        _countryService = countryService;
        _customerService = customerService;
        _contextAccessor = contextAccessor;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<Country?> GetCountry(Customer? customer)
    {
        var chosen = customer?.GetUserFieldFromEntity<string>(SystemCustomerFieldNames.CountryId);
        if (Published(await _countryService.GetCountryById(chosen)) is { } chosenCountry)
            return chosenCountry;

        //not saved, so browsing never writes a guest to the database
        var header = _httpContextAccessor.HttpContext?.Request.Headers[CloudflareCountryHeader].ToString();
        if (IsCountryCode(header) &&
            Published(await _countryService.GetCountryByTwoLetterIsoCode(header!.ToUpperInvariant())) is { } detected)
            return detected;

        return Published(
            await _countryService.GetCountryById(_contextAccessor.StoreContext.CurrentStore?.DefaultCountryId));
    }

    public async Task<bool> SetCountry(Customer customer, string twoLetterIsoCode)
    {
        if (!IsCountryCode(twoLetterIsoCode)) return false;
        var country = Published(await _countryService.GetCountryByTwoLetterIsoCode(twoLetterIsoCode.ToUpperInvariant()));
        if (country == null) return false;

        await _customerService.UpdateUserField(customer, SystemCustomerFieldNames.CountryId, country.Id);
        return true;
    }

    internal static bool IsCountryCode(string? code) =>
        code is { Length: 2 } && char.IsAsciiLetter(code[0]) && char.IsAsciiLetter(code[1]) &&
        !code.Equals("XX", StringComparison.OrdinalIgnoreCase) && !code.Equals("T1", StringComparison.OrdinalIgnoreCase);

    private static Country? Published(Country? country) => country is { Published: true } ? country : null;
}
