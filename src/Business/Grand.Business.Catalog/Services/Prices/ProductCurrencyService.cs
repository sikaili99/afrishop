using Grand.Domain.Orders;
using Grand.Business.Core.Interfaces.Catalog.Prices;
using Grand.Business.Core.Interfaces.Catalog.Products;
using Grand.Business.Core.Interfaces.Common.Directory;
using Grand.Business.Core.Interfaces.Customers;
using Grand.Domain.Catalog;
using Grand.Domain.Directory;

namespace Grand.Business.Catalog.Services.Prices;

public class ProductCurrencyService : IProductCurrencyService
{
    private readonly ICurrencyService _currencyService;
    private readonly IProductService _productService;
    private readonly IVendorService _vendorService;

    public ProductCurrencyService(ICurrencyService currencyService, IVendorService vendorService,
        IProductService productService)
    {
        _currencyService = currencyService;
        _vendorService = vendorService;
        _productService = productService;
    }

    public async Task<Currency> GetProductCurrency(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (await Published(product.CurrencyCode) is { } own)
            return own;

        if (!string.IsNullOrEmpty(product.VendorId) &&
            await _vendorService.GetVendorById(product.VendorId) is { } vendor &&
            await Published(vendor.CurrencyCode) is { } vendorCurrency)
            return vendorCurrency;

        return await _currencyService.GetPrimaryStoreCurrency()
               ?? throw new InvalidOperationException("The store has no primary currency");
    }

    public async Task<Currency?> GetCartCurrency(IEnumerable<ShoppingCartItem> cart)
    {
        ArgumentNullException.ThrowIfNull(cart);

        Currency? found = null;
        foreach (var item in cart.Where(x => x.ShoppingCartTypeId is ShoppingCartType.ShoppingCart or ShoppingCartType.Auctions))
        {
            if (await _productService.GetProductById(item.ProductId) is not { } product) continue;
            var currency = await GetProductCurrency(product);
            if (found != null && found.Id != currency.Id) return null;
            found = currency;
        }

        return found;
    }

    public async Task SetSellerPrice(Product product, double price)
    {
        ArgumentNullException.ThrowIfNull(product);
        ArgumentException.ThrowIfNullOrEmpty(product.Id);

        var currency = await GetProductCurrency(product);
        var primary = await _currencyService.GetPrimaryStoreCurrency();
        if (primary == null || primary.Id == currency.Id)
        {
            product.Price = price;
            await _productService.UpdateProductField(product, x => x.Price, product.Price);
            return;
        }

        var existing = product.ProductPrices.FirstOrDefault(x => x.CurrencyCode == currency.CurrencyCode);
        if (existing != null)
        {
            existing.Price = price;
            await _productService.UpdateProductPrice(existing);
        }
        else
        {
            var productPrice = new ProductPrice
                { ProductId = product.Id, CurrencyCode = currency.CurrencyCode, Price = price };
            await _productService.InsertProductPrice(productPrice);
            product.ProductPrices.Add(productPrice);
        }

        product.Price = Math.Round(await _currencyService.ConvertToPrimaryStoreCurrency(price, currency), 2);
        await _productService.UpdateProductField(product, x => x.Price, product.Price);
    }

    public async Task<double> GetSellerPrice(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        var currency = await GetProductCurrency(product);
        return product.ProductPrices.FirstOrDefault(x => x.CurrencyCode == currency.CurrencyCode)?.Price
               ?? await _currencyService.ConvertFromPrimaryStoreCurrency(product.Price, currency);
    }

    private async Task<Currency?> Published(string? code) =>
        string.IsNullOrEmpty(code) ? null : await _currencyService.GetCurrencyByCode(code) is { Published: true } c ? c : null;
}
