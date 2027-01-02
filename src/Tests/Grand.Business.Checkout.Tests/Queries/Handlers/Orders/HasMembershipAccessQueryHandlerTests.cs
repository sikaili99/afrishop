using Grand.Business.Checkout.Queries.Handlers.Orders;
using Grand.Business.Core.Extensions;
using Grand.Business.Core.Interfaces.Checkout.Orders;
using Grand.Business.Core.Queries.Checkout.Orders;
using Grand.Domain.Orders;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace Grand.Business.Checkout.Tests.Queries.Handlers.Orders;

[TestClass]
public class HasMembershipAccessQueryHandlerTests
{
    private static readonly DateTime Now = new(2027, 1, 15, 12, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    [DataRow(RecurringPaymentStatus.Pending, false)]
    [DataRow(RecurringPaymentStatus.Active, true)]
    [DataRow(RecurringPaymentStatus.PastDue, true)]
    [DataRow(RecurringPaymentStatus.Completed, false)]
    public void GrantsAccess_FollowsTheStatus(RecurringPaymentStatus status, bool expected)
    {
        Assert.AreEqual(expected, new RecurringPayment { Status = status }.GrantsAccess(Now));
    }

    [TestMethod]
    [DataRow(1, true)]
    [DataRow(-1, false)]
    public void GrantsAccess_Cancelled_LastsUntilTheEndOfThePaidCycle(int daysLeft, bool expected)
    {
        var recurringPayment = new RecurringPayment {
            Status = RecurringPaymentStatus.Cancelled, NextPaymentDateUtc = Now.AddDays(daysLeft)
        };

        Assert.AreEqual(expected, recurringPayment.GrantsAccess(Now));
    }

    [TestMethod]
    public void GrantsAccess_CancelledWithoutAPaidCycle_GivesNothing()
    {
        Assert.IsFalse(new RecurringPayment { Status = RecurringPaymentStatus.Cancelled }.GrantsAccess(Now));
    }

    [TestMethod]
    public async Task Handle_CycleOrder_UsesTheInitialOrdersMembership()
    {
        var service = new Mock<IRecurringPaymentService>();
        service.Setup(x => x.GetRecurringPaymentByInitialOrderId("o1"))
            .ReturnsAsync(new RecurringPayment { Status = RecurringPaymentStatus.Active });
        var handler = new HasMembershipAccessQueryHandler(service.Object);

        Assert.IsTrue(await handler.Handle(new HasMembershipAccessQuery { Order = new Order { Id = "o1" } },
            CancellationToken.None));
        Assert.IsTrue(await handler.Handle(
            new HasMembershipAccessQuery { Order = new Order { Id = "o3", InitialOrderId = "o1" } },
            CancellationToken.None));
    }

    [TestMethod]
    public async Task Handle_OrderWithoutARecurringPayment_GivesNothing()
    {
        var handler = new HasMembershipAccessQueryHandler(new Mock<IRecurringPaymentService>().Object);

        Assert.IsFalse(await handler.Handle(new HasMembershipAccessQuery { Order = new Order { Id = "o9" } },
            CancellationToken.None));
    }
}
