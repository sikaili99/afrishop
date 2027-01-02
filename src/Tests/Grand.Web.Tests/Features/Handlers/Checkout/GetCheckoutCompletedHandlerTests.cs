using Grand.Business.Core.Interfaces.Catalog.Products;
using Grand.Business.Core.Queries.Checkout.Orders;
using Grand.Domain.Catalog;
using Grand.Domain.Localization;
using Grand.Domain.Orders;
using Grand.Domain.Payments;
using Grand.Web.Features.Handlers.Checkout;
using Grand.Web.Features.Models.Checkout;
using Grand.Mediator;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace Grand.Web.Tests.Features.Handlers.Checkout;

[TestClass]
public class GetCheckoutCompletedHandlerTests
{
    private readonly Mock<IProductService> _productService = new();
    private readonly Mock<IMediator> _mediator = new();
    private GetCheckoutCompletedHandler _handler = null!;

    [TestInitialize]
    public void Init()
    {
        _productService.Setup(x => x.GetProductById("ebook", It.IsAny<bool>())).ReturnsAsync(new Product {
            Id = "ebook", Name = "E-book", IsDownload = true, DownloadId = "file1",
            DownloadActivationTypeId = DownloadActivationType.WhenOrderIsPaid
        });
        _productService.Setup(x => x.GetProductById("call", It.IsAny<bool>())).ReturnsAsync(new Product {
            Id = "call", Name = "Coaching call", DeliveryContent = "Book at https://example.com/book"
        });
        _productService.Setup(x => x.GetProductById("club", It.IsAny<bool>())).ReturnsAsync(new Product {
            Id = "club", Name = "Writers circle", IsRecurring = true, DeliveryContent = "Join at https://example.com/club"
        });
        _handler = new GetCheckoutCompletedHandler(_productService.Object, _mediator.Object);
    }

    private static Order Order(bool paid)
    {
        var order = new Order {
            Id = "o1", Code = "ABC123", PaymentStatusId = paid ? PaymentStatus.Paid : PaymentStatus.Pending,
            PaidDateUtc = paid ? DateTime.UtcNow : null
        };
        order.OrderItems.Add(new OrderItem { ProductId = "ebook", OrderItemGuid = Guid.NewGuid() });
        order.OrderItems.Add(new OrderItem { ProductId = "call", OrderItemGuid = Guid.NewGuid() });
        order.OrderItems.Add(new OrderItem { ProductId = "gone", OrderItemGuid = Guid.NewGuid() });
        return order;
    }

    private Task<Web.Models.Checkout.CheckoutCompletedModel> Handle(Order order) =>
        _handler.Handle(new GetCheckoutCompleted { Order = order, Language = new Language { Id = "en" } },
            CancellationToken.None);

    [TestMethod]
    public async Task PaidOrder_GivesTheFileAndTheCreatorsMessage()
    {
        var order = Order(paid: true);

        var model = await Handle(order);

        Assert.AreEqual("ABC123", model.OrderCode);
        var download = model.Downloads.Single();
        Assert.AreEqual("E-book", download.ProductName);
        Assert.IsTrue(download.DownloadAllowed);
        Assert.AreEqual(order.OrderItems.First().OrderItemGuid, download.OrderItemGuid);
        var delivery = model.Deliveries.Single();
        Assert.AreEqual("Coaching call", delivery.ProductName);
        StringAssert.Contains(delivery.ContentHtml, "href=\"https://example.com/book\"");
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Membership_ShowsItsContentWhileTheMembershipLasts(bool lasts)
    {
        _mediator.Setup(x => x.Send(It.Is<HasMembershipAccessQuery>(q => q.Order.Id == "m1"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(lasts);
        var order = new Order { Id = "m1", PaymentStatusId = PaymentStatus.Paid, PaidDateUtc = DateTime.UtcNow };
        order.OrderItems.Add(new OrderItem { ProductId = "club", OrderItemGuid = Guid.NewGuid() });

        var model = await Handle(order);

        Assert.AreEqual(lasts, model.Deliveries.Single().ContentHtml != null);
    }

    [TestMethod]
    public async Task UnpaidOrder_ListsWhatIsComingButGivesNothingYet()
    {
        var model = await Handle(Order(paid: false));

        Assert.IsFalse(model.Downloads.Single().DownloadAllowed);
        Assert.IsTrue(model.Downloads.Single().HasFile);
        Assert.IsNull(model.Deliveries.Single().ContentHtml);
    }
}
