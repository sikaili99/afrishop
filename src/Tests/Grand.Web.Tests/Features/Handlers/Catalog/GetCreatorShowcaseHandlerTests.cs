using Grand.Business.Core.Interfaces.Catalog.Products;
using Grand.Business.Core.Interfaces.Customers;
using Grand.Business.Core.Interfaces.Storage;
using Grand.Business.Core.Utilities.Catalog;
using Grand.Domain;
using Grand.Domain.Catalog;
using Grand.Domain.Customers;
using Grand.Domain.Localization;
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
public class GetCreatorShowcaseHandlerTests
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IProductService> _productService = new();
    private readonly Mock<IVendorService> _vendorService = new();
    private GetCreatorShowcaseHandler _handler = null!;

    [TestInitialize]
    public void Init()
    {
        var workContext = new Mock<IWorkContext>();
        workContext.Setup(x => x.CurrentCustomer).Returns(new Customer());
        workContext.Setup(x => x.WorkingLanguage).Returns(new Language { Id = "lang" });
        var storeContext = new Mock<IStoreContext>();
        storeContext.Setup(x => x.CurrentStore).Returns(new StoreEntity { Id = "store" });
        var contextAccessor = new Mock<IContextAccessor>();
        contextAccessor.Setup(x => x.WorkContext).Returns(workContext.Object);
        contextAccessor.Setup(x => x.StoreContext).Returns(storeContext.Object);

        _mediator.Setup(x => x.Send(It.IsAny<GetProductOverview>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetProductOverview q, CancellationToken _) =>
                q.Products.Select(p => new ProductOverviewModel { Id = p.Id, Name = p.Name }));

        _handler = new GetCreatorShowcaseHandler(_vendorService.Object, _productService.Object,
            new Mock<IPictureService>().Object, _mediator.Object, contextAccessor.Object);
    }

    private void Vendors(params Domain.Vendors.Vendor[] vendors) =>
        _vendorService.Setup(x => x.GetAllVendors("", 0, It.IsAny<int>(), false))
            .ReturnsAsync(new PagedList<Domain.Vendors.Vendor>(vendors, 0, 12));

    private void ProductsOf(string vendorId, int total)
    {
        var products = Enumerable.Range(1, Math.Min(total, 6))
            .Select(i => new Product { Id = $"{vendorId}-p{i}", Name = $"{vendorId} {i}" }).ToList();
        _productService.Setup(x => x.SearchProducts(It.IsAny<CatalogAccess>(), false, 0, 6, null, "", "",
                vendorId, "", null, true, false, null, null, null, null, "", null, false, true, false, "", null, null,
                It.IsAny<ProductSortingEnum>(), null))
            .ReturnsAsync((new PagedList<Product>(products, 0, 6, total), (IList<string>)new List<string>()));
    }

    [TestMethod]
    public async Task Handle_FeaturesTheCreatorWithTheMostProducts()
    {
        Vendors(new Domain.Vendors.Vendor { Id = "a", Name = "Ama", SeName = "ama" },
            new Domain.Vendors.Vendor { Id = "b", Name = "Bwalya", SeName = "bwalya" });
        ProductsOf("a", 2);
        ProductsOf("b", 9);

        var model = await _handler.Handle(new GetCreatorShowcase(), CancellationToken.None);

        Assert.AreEqual("bwalya", model.Featured!.SeName);
        Assert.AreEqual(6, model.Products.Count);
        Assert.IsTrue(model.Products.All(x => x.Id!.StartsWith("b-")));
        Assert.AreEqual(2, model.CreatorCount);
        CollectionAssert.AreEqual(new[] { "Ama", "Bwalya" }, model.Creators.Select(x => x.Name).ToArray());
    }

    [TestMethod]
    public async Task Handle_NoCreatorHasProducts_HasNoPreview()
    {
        Vendors(new Domain.Vendors.Vendor { Id = "a", Name = "Ama", SeName = "ama" });
        ProductsOf("a", 0);

        var model = await _handler.Handle(new GetCreatorShowcase(), CancellationToken.None);

        Assert.IsNull(model.Featured);
        Assert.AreEqual(0, model.Products.Count);
        _mediator.Verify(x => x.Send(It.IsAny<GetProductOverview>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
