using Grand.Domain.Customers;
using Grand.Domain.Directory;

namespace Grand.Web.Common.Countries;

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

    /// <summary>
    ///     The currency of the buyer's country when the store has it published, else null. Shown only as a hint
    ///     next to the seller's price; buyers always pay in the currency the seller set.
    /// </summary>
    Task<Currency?> GetLocalCurrency(Customer? customer);
}
