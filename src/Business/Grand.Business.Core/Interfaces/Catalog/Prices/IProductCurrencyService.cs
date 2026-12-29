using Grand.Domain.Orders;
using Grand.Domain.Catalog;
using Grand.Domain.Directory;

namespace Grand.Business.Core.Interfaces.Catalog.Prices;

/// <summary>
///     The currency a product is sold in, as its seller set it
/// </summary>
public interface IProductCurrencyService
{
    /// <summary>
    ///     The product's own currency, else its vendor's default currency, else the store's primary currency.
    ///     A currency that is not published falls back to the next one.
    /// </summary>
    Task<Currency> GetProductCurrency(Product product);

    /// <summary>
    ///     The one currency the cart's products are sold in; null for an empty cart or one mixing currencies
    /// </summary>
    Task<Currency?> GetCartCurrency(IEnumerable<ShoppingCartItem> cart);

    /// <summary>
    ///     Saves the seller's price for a product that is already stored: the exact amount in ProductPrices and
    ///     its primary currency equivalent in Price, which sorting and price filters use
    /// </summary>
    Task SetSellerPrice(Product product, double price);

    /// <summary>
    ///     The seller's price in the product's currency
    /// </summary>
    Task<double> GetSellerPrice(Product product);
}
