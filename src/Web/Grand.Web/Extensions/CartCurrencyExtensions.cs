using Grand.Business.Core.Interfaces.Catalog.Prices;
using Grand.Business.Core.Interfaces.Catalog.Products;
using Grand.Business.Core.Interfaces.Customers;
using Grand.Domain.Customers;
using Grand.Domain.Orders;
using Grand.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Grand.Web.Extensions;

public static class CartCurrencyExtensions
{
    /// <summary>
    ///     Makes the customer's currency the one the cart's products are priced in, so the cart is paid in the
    ///     sellers' currency. Returns the new currency when it changed, as the current request still has the old one.
    /// </summary>
    public static async Task<Domain.Directory.Currency?> AlignCartCurrency(this IServiceProvider services, IContextAccessor contextAccessor,
        IEnumerable<ShoppingCartItem> cart)
    {
        var productCurrencyService = services.GetService<IProductCurrencyService>();
        var productService = services.GetService<IProductService>();
        var customerService = services.GetService<ICustomerService>();
        if (productCurrencyService == null || productService == null || customerService == null) return null;

        var currencies = new Dictionary<string, Domain.Directory.Currency>();
        foreach (var item in cart.Where(x => x.ShoppingCartTypeId is ShoppingCartType.ShoppingCart or ShoppingCartType.Auctions))
        {
            if (await productService.GetProductById(item.ProductId) is not { } product) continue;
            var currency = await productCurrencyService.GetProductCurrency(product);
            currencies[currency.Id] = currency;
        }

        if (currencies.Count != 1) return null;
        var cartCurrency = currencies.Values.Single();
        if (cartCurrency.Id == contextAccessor.WorkContext.WorkingCurrency.Id) return null;

        await customerService.UpdateUserField(contextAccessor.WorkContext.CurrentCustomer,
            SystemCustomerFieldNames.CurrencyId, cartCurrency.Id, contextAccessor.StoreContext.CurrentStore.Id);
        return cartCurrency;
    }
}
