using Grand.Business.Core.Extensions;
using Grand.Business.Core.Interfaces.Catalog.Products;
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

    public GetCheckoutCompletedHandler(IProductService productService)
    {
        _productService = productService;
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
                    ContentHtml = order.IsDeliveryContentAllowed(product) ? product.DeliveryContent.ToDeliveryHtml() : null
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
