using Grand.Business.Catalog.Services.Prices;
using Grand.Business.Core.Interfaces.Catalog.Products;
using Grand.Business.Core.Interfaces.Common.Directory;
using Grand.Business.Core.Interfaces.Customers;
using Grand.Domain.Catalog;
using Grand.Domain.Directory;
using Grand.Domain.Orders;
using Grand.Domain.Vendors;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace Grand.Business.Catalog.Tests.Services.Prices;

[TestClass]
public class ProductCurrencyServiceTests
{
    private readonly Currency _usd = new() { Id = "usd", CurrencyCode = "USD", Published = true };
    private readonly Currency _zmw = new() { Id = "zmw", CurrencyCode = "ZMW", Published = true };
    private readonly Mock<IProductService> _productService = new();
    private ProductCurrencyService _service = null!;

    [TestInitialize]
    public void Init()
    {
        var currencyService = new Mock<ICurrencyService>();
        currencyService.Setup(x => x.GetCurrencyByCode("USD")).ReturnsAsync(_usd);
        currencyService.Setup(x => x.GetCurrencyByCode("ZMW")).ReturnsAsync(_zmw);
        currencyService.Setup(x => x.GetCurrencyByCode("EUR"))
            .ReturnsAsync(new Currency { Id = "eur", CurrencyCode = "EUR", Published = false });
        currencyService.Setup(x => x.GetPrimaryStoreCurrency()).ReturnsAsync(_usd);

        var vendorService = new Mock<IVendorService>();
        vendorService.Setup(x => x.GetVendorById("lusaka")).ReturnsAsync(new Vendor { CurrencyCode = "ZMW" });

        _service = new ProductCurrencyService(currencyService.Object, vendorService.Object, _productService.Object);
    }

    private void GivenProduct(string id, string? currencyCode = null, string? vendorId = null) =>
        _productService.Setup(x => x.GetProductById(id, It.IsAny<bool>()))
            .ReturnsAsync(new Product { Id = id, CurrencyCode = currencyCode, VendorId = vendorId });

    private static ShoppingCartItem Item(string productId, ShoppingCartType type = ShoppingCartType.ShoppingCart) =>
        new() { ProductId = productId, ShoppingCartTypeId = type };

    [TestMethod]
    public async Task GetProductCurrency_OwnCurrencyFirst_ThenTheVendors_ThenThePrimary()
    {
        Assert.AreEqual(_zmw, await _service.GetProductCurrency(new Product { CurrencyCode = "ZMW", VendorId = "x" }));
        Assert.AreEqual(_zmw, await _service.GetProductCurrency(new Product { VendorId = "lusaka" }));
        Assert.AreEqual(_usd, await _service.GetProductCurrency(new Product { CurrencyCode = "EUR" }));
    }

    [TestMethod]
    public async Task GetCartCurrency_OneCurrency_IsTheCartsCurrency()
    {
        GivenProduct("a", "ZMW");
        GivenProduct("b", vendorId: "lusaka");

        Assert.AreEqual(_zmw, await _service.GetCartCurrency([Item("a"), Item("b")]));
    }

    [TestMethod]
    public async Task GetCartCurrency_MixedCurrencies_IsNone()
    {
        GivenProduct("a", "ZMW");
        GivenProduct("b", "USD");

        Assert.IsNull(await _service.GetCartCurrency([Item("a"), Item("b")]));
    }

    [TestMethod]
    public async Task GetCartCurrency_LeavesTheWishlistAndMissingProductsOut()
    {
        GivenProduct("a", "ZMW");
        GivenProduct("b", "USD");

        Assert.AreEqual(_zmw,
            await _service.GetCartCurrency([Item("a"), Item("b", ShoppingCartType.Wishlist), Item("gone")]));
        Assert.IsNull(await _service.GetCartCurrency([]));
    }
}
