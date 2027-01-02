using Grand.Business.Core.Extensions;
using Grand.Business.Core.Interfaces.Catalog.Products;
using Grand.Business.Core.Queries.Checkout.Orders;
using Grand.Domain.Orders;
using Grand.Mediator;
using Grand.Web.Extensions;
using Grand.Web.Features.Models.Checkout;
using Grand.Web.Models.Checkout;

namespace Grand.Web.Features.Handlers.Checkout;

/// <summary>
///     The thank-you page: what the buyer gets from each creator, and their files, as soon as the order allows them
/// </summary>
public class GetCheckoutCompletedHandler : IRequestHandler<GetCheckoutCompleted, CheckoutCompletedModel>
{
    private readonly IProductService _productService;

    private readonly IMediator _mediator;

    public GetCheckoutCompletedHandler(IProductService productService, IMediator mediator)
    {
        _productService = productService;
        _mediator = mediator;
    }

    public async Task<CheckoutCompletedModel> Handle(GetCheckoutCompleted request, CancellationToken cancellationToken)
    {
        var order = request.Order;
        var model = new CheckoutCompletedModel {
            OrderId = order.Id,
            OrderNumber = order.OrderNumber,
            OrderCode = order.Code
        };

        foreach (var orderItem in order.OrderItems)
        {
            if (await _productService.GetProductById(orderItem.ProductId) is not { } product) continue;
            var productName = product.GetTranslation(x => x.Name, request.Language.Id);

            if (!string.IsNullOrWhiteSpace(product.DeliveryContent))
                model.Deliveries.Add(new CheckoutCompletedModel.DeliveryItem {
                    ProductName = productName,
                    ContentHtml = order.IsDeliveryContentAllowed(product) && (!product.IsRecurring ||
                                  await _mediator.Send(new HasMembershipAccessQuery { Order = order }, cancellationToken))
                        ? product.DeliveryContent.ToDeliveryHtml()
                        : null
                });

            if (product.IsDownload)
                model.Downloads.Add(new CheckoutCompletedModel.DownloadItem {
                    ProductName = productName,
                    OrderItemGuid = orderItem.OrderItemGuid,
                    HasFile = !string.IsNullOrEmpty(product.DownloadId),
                    DownloadAllowed = !string.IsNullOrEmpty(product.DownloadId) && order.IsDownloadAllowed(orderItem, product)
                });
        }

        return model;
    }
}
