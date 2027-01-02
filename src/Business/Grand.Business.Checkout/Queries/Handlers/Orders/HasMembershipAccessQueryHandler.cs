using Grand.Business.Core.Extensions;
using Grand.Business.Core.Interfaces.Checkout.Orders;
using Grand.Business.Core.Queries.Checkout.Orders;
using Grand.Mediator;

namespace Grand.Business.Checkout.Queries.Handlers.Orders;

public class HasMembershipAccessQueryHandler(IRecurringPaymentService recurringPaymentService)
    : IRequestHandler<HasMembershipAccessQuery, bool>
{
    public async Task<bool> Handle(HasMembershipAccessQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request.Order);

        //a cycle order is a copy of the initial order, which the recurring payment was started for
        var initialOrderId = string.IsNullOrEmpty(request.Order.InitialOrderId)
            ? request.Order.Id
            : request.Order.InitialOrderId;
        var recurringPayment = await recurringPaymentService.GetRecurringPaymentByInitialOrderId(initialOrderId);
        return recurringPayment != null && recurringPayment.GrantsAccess(DateTime.UtcNow);
    }
}
