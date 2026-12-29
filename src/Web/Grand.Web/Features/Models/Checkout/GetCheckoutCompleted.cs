using Grand.Domain.Localization;
using Grand.Domain.Orders;
using Grand.Mediator;
using Grand.Web.Models.Checkout;

namespace Grand.Web.Features.Models.Checkout;

public class GetCheckoutCompleted : IRequest<CheckoutCompletedModel>
{
    public required Order Order { get; set; }
    public required Language Language { get; set; }
}
