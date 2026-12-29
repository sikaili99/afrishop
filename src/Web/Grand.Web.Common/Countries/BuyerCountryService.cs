using Grand.Business.Core.Interfaces.Common.Directory;
using Grand.Business.Core.Interfaces.Customers;
using Grand.Domain.Common;
using Grand.Domain.Customers;
using Grand.Domain.Directory;
using Grand.Infrastructure;
using System.Globalization;
using Microsoft.AspNetCore.Http;

namespace Grand.Web.Common.Countries;

public class BuyerCountryService : IBuyerCountryService
{
    /// <summary>
    ///     Set by Cloudflare on every proxied request: ISO alpha-2, "XX" when unknown, "T1" for Tor.
    /// </summary>
    public const string CloudflareCountryHeader = "CF-IPCountry";

    private readonly IContextAccessor _contextAccessor;
    private readonly ICountryService _countryService;
    private readonly ICurrencyService _currencyService;
    private readonly ICustomerService _customerService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public BuyerCountryService(
        ICountryService countryService,
        ICustomerService customerService,
        IContextAccessor contextAccessor,
        IHttpContextAccessor httpContextAccessor,
        ICurrencyService currencyService)
    {
        _currencyService = currencyService;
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

    public async Task<Currency?> GetLocalCurrency(Customer? customer)
    {
        var storeId = _contextAccessor.StoreContext.CurrentStore?.Id;
        if (string.IsNullOrEmpty(storeId)) return null;
        if (await GetCountry(customer) is not { } country) return null;

        string code;
        try
        {
            code = new RegionInfo(country.TwoLetterIsoCode).ISOCurrencySymbol;
        }
        catch (ArgumentException)
        {
            return null;
        }

        var currency = await _currencyService.GetCurrencyByCode(code);
        if (currency is not { Published: true }) return null;
        return (await _currencyService.GetAllCurrencies(storeId: storeId)).Any(c => c.Id == currency.Id) ? currency : null;
    }

    internal static bool IsCountryCode(string? code) =>
        code is { Length: 2 } && char.IsAsciiLetter(code[0]) && char.IsAsciiLetter(code[1]) &&
        !code.Equals("XX", StringComparison.OrdinalIgnoreCase) && !code.Equals("T1", StringComparison.OrdinalIgnoreCase);

    private static Country? Published(Country? country) => country is { Published: true } ? country : null;
}
