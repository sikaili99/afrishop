using Grand.Domain.Orders;
using Grand.Mediator;

namespace Grand.Business.Core.Queries.Checkout.Orders;

/// <summary>
///     Whether an order for a recurring product, such as a membership, still gives the buyer what the product
///     delivers: its recurring payment is being charged, or the buyer cancelled it and the last paid cycle has not run out
/// </summary>
public class HasMembershipAccessQuery : IRequest<bool>
{
    public required Order Order { get; set; }
}
