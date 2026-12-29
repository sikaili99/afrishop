using Grand.Business.Core.Interfaces.Catalog.Products;
using Grand.Business.Core.Utilities.Catalog;
using Grand.Domain;
using Grand.Domain.Catalog;
using Grand.Domain.Customers;
using Grand.Infrastructure;
using Grand.Mediator;
using Grand.Web.Features.Handlers.Catalog;
using Grand.Web.Features.Models.Catalog;
using Grand.Web.Features.Models.Products;
using Grand.Web.Models.Catalog;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using StoreEntity = Grand.Domain.Stores.Store;

namespace Grand.Web.Tests.Features.Handlers.Catalog;

[TestClass]
public class GetCreatorProductsHandlerTests
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IProductService> _productService = new();
    private GetCreatorProductsHandler _handler = null!;

    [TestInitialize]
    public void Init()
    {
        var workContext = new Mock<IWorkContext>();
        workContext.Setup(x => x.CurrentCustomer).Returns(new Customer());
        var storeContext = new Mock<IStoreContext>();
        storeContext.Setup(x => x.CurrentStore).Returns(new StoreEntity { Id = "store" });
        var contextAccessor = new Mock<IContextAccessor>();
        contextAccessor.Setup(x => x.WorkContext).Returns(workContext.Object);
        contextAccessor.Setup(x => x.StoreContext).Returns(storeContext.Object);

        _mediator.Setup(x => x.Send(It.IsAny<GetProductOverview>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetProductOverview q, CancellationToken _) =>
                q.Products.Select(p => new ProductOverviewModel { Id = p.Id, Name = p.Name }));

        _handler = new GetCreatorProductsHandler(_productService.Object, _mediator.Object, contextAccessor.Object);
    }

    private void ProductsOfV1(params string[] ids)
    {
        var products = ids.Select(id => new Product { Id = id, Name = id }).ToList();
        _productService.Setup(x => x.SearchProducts(It.IsAny<CatalogAccess>(), false, 0, 5, null, "", "",
                "v1", "", null, true, false, null, null, null, null, "", null, false, true, false, "", null, null,
                It.IsAny<ProductSortingEnum>(), null))
            .ReturnsAsync((new PagedList<Product>(products, 0, 5, products.Count), (IList<string>)new List<string>()));
    }

    [TestMethod]
    public async Task Handle_LeavesOutTheProductBeingViewed()
    {
        ProductsOfV1("a", "b", "c", "d", "e");

        var result = await _handler.Handle(new GetCreatorProducts { VendorId = "v1", ExcludeProductId = "b" },
            CancellationToken.None);

        CollectionAssert.AreEqual(new[] { "a", "c", "d", "e" }, result.Select(x => x.Id).ToArray());
    }

    [TestMethod]
    public async Task Handle_OnlyTheViewedProduct_ReturnsNothing()
    {
        ProductsOfV1("b");

        var result = await _handler.Handle(new GetCreatorProducts { VendorId = "v1", ExcludeProductId = "b" },
            CancellationToken.None);

        Assert.AreEqual(0, result.Count);
        _mediator.Verify(x => x.Send(It.IsAny<GetProductOverview>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
