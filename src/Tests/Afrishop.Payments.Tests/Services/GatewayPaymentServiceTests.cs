using Afrishop.Payments.Domain;
using Afrishop.Payments.Gateways;
using Afrishop.Payments.Services;
using Grand.Business.Core.Commands.Checkout.Orders;
using Grand.Business.Core.Interfaces.Checkout.Payments;
using Grand.Business.Core.Queries.Checkout.Orders;
using Grand.Data.Tests.MongoDb;
using Grand.Domain.Payments;
using Grand.Mediator;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace Afrishop.Payments.Tests.Services;

[TestClass]
public class GatewayPaymentServiceTests
{
    private const string Gateway = "Payments.Test";
    private readonly Guid _orderGuid = Guid.NewGuid();
    private MongoDBRepositoryTest<GatewayPaymentAttempt> _attempts = null!;
    private Mock<IMediator> _mediator = null!;
    private TestClock _time = null!;
    private PaymentTransaction _transaction = null!;
    private GatewayPaymentService _service = null!;

    [TestInitialize]
    public void Init()
    {
        _attempts = new MongoDBRepositoryTest<GatewayPaymentAttempt>();
        //the repository stamps CreatedOnUtc with the real time
        _time = new TestClock(DateTimeOffset.UtcNow);
        _transaction = new PaymentTransaction {
            OrderGuid = _orderGuid, OrderCode = "ABC123", CurrencyCode = "ZMW", TransactionAmount = 150,
            PaymentMethodSystemName = Gateway, TransactionStatus = TransactionStatus.Pending
        };
        var transactions = new Mock<IPaymentTransactionService>();
        transactions.Setup(x => x.GetOrderByGuid(_orderGuid)).ReturnsAsync(() => _transaction);
        _mediator = new Mock<IMediator>();
        _mediator.Setup(x => x.Send(It.IsAny<CanMarkPaymentTransactionAsPaidQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _transaction.TransactionStatus != TransactionStatus.Paid);
        _mediator.Setup(x => x.Send(It.IsAny<MarkAsPaidCommand>(), It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                //slow enough for a second request to arrive while the first one is marking the order paid
                await Task.Delay(50);
                _transaction.TransactionStatus = TransactionStatus.Paid;
                return true;
            });
        _service = new GatewayPaymentService(_attempts, [], transactions.Object, _mediator.Object,
            NullLogger<GatewayPaymentService>.Instance, _time);
    }

    private async Task<GatewayPaymentAttempt> StoredAttempt(GatewayPaymentStatus status = GatewayPaymentStatus.Pending)
    {
        var attempt = new GatewayPaymentAttempt {
            Gateway = Gateway, Reference = GatewayPaymentService.NewReference(), OrderGuid = _orderGuid,
            Amount = 150, CurrencyCode = "ZMW", Status = status
        };
        return await _attempts.InsertAsync(attempt);
    }

    private static GatewayStatusResult Paid(double amount = 150, string currency = "ZMW") =>
        new() { Status = GatewayPaymentStatus.Successful, Amount = amount, CurrencyCode = currency };

    [TestMethod]
    public async Task Apply_ConfirmedPayment_MarksTheOrderPaid()
    {
        var attempt = await StoredAttempt();

        await _service.Apply(attempt, Paid());

        _mediator.Verify(x => x.Send(It.IsAny<MarkAsPaidCommand>(), It.IsAny<CancellationToken>()), Times.Once);
        var stored = await _attempts.GetByIdAsync(attempt.Id);
        Assert.AreEqual(GatewayPaymentStatus.Successful, stored!.Status);
        Assert.IsNotNull(stored.PaidOnUtc);
    }

    [TestMethod]
    public async Task Apply_TwoRequestsConfirmTheSamePaymentAtOnce_TheOrderIsPaidOnce()
    {
        var attempt = await StoredAttempt();
        var webhookCopy = await _attempts.GetByIdAsync(attempt.Id);
        var pollCopy = await _attempts.GetByIdAsync(attempt.Id);

        await Task.WhenAll(_service.Apply(webhookCopy!, Paid()), _service.Apply(pollCopy!, Paid()));

        _mediator.Verify(x => x.Send(It.IsAny<MarkAsPaidCommand>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.IsNotNull((await _attempts.GetByIdAsync(attempt.Id))!.PaidOnUtc);
    }

    [TestMethod]
    public async Task Apply_AStatusCheckAfterThePayment_KeepsItPaid()
    {
        var attempt = await StoredAttempt();
        var staleCopy = await _attempts.GetByIdAsync(attempt.Id);
        await _service.Apply(attempt, Paid());

        await _service.Apply(staleCopy!, new GatewayStatusResult { Status = GatewayPaymentStatus.Pending, TransientError = true });

        Assert.IsNotNull((await _attempts.GetByIdAsync(attempt.Id))!.PaidOnUtc);
    }

    [TestMethod]
    public async Task Apply_MarkingPaidFails_AnotherRequestCanTryAgain()
    {
        var attempt = await StoredAttempt();
        _mediator.SetupSequence(x => x.Send(It.IsAny<MarkAsPaidCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("database down"))
            .ReturnsAsync(true);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.Apply(attempt, Paid()));
        await _service.Apply((await _attempts.GetByIdAsync(attempt.Id))!, Paid());

        _mediator.Verify(x => x.Send(It.IsAny<MarkAsPaidCommand>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        Assert.IsNotNull((await _attempts.GetByIdAsync(attempt.Id))!.PaidOnUtc);
    }

    [TestMethod]
    public async Task Apply_TransientError_LeavesTheStatus()
    {
        var attempt = await StoredAttempt(GatewayPaymentStatus.OtpRequired);

        await _service.Apply(attempt, GatewayStatusResult.Unreachable("timeout"));

        Assert.AreEqual(GatewayPaymentStatus.OtpRequired, (await _attempts.GetByIdAsync(attempt.Id))!.Status);
    }

    [TestMethod]
    public async Task Apply_NoOutcomeAfterADay_FailsTheAttempt()
    {
        var attempt = await StoredAttempt();
        _time.Advance(GatewayPaymentService.AbandonAfter + TimeSpan.FromMinutes(1));

        await _service.Apply(attempt, new GatewayStatusResult { Status = GatewayPaymentStatus.NotFound });

        Assert.AreEqual(GatewayPaymentStatus.Failed, (await _attempts.GetByIdAsync(attempt.Id))!.Status);
        _mediator.Verify(x => x.Send(It.IsAny<MarkAsPaidCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public void PaysTheOrder_FullAmountInTheOrdersCurrency_Pays()
    {
        Assert.IsTrue(GatewayPaymentService.PaysTheOrder(_transaction, Paid(), out _));
        Assert.IsTrue(GatewayPaymentService.PaysTheOrder(_transaction, Paid(149.99), out _));
    }

    [TestMethod]
    public void PaysTheOrder_Underpaid_WrongCurrency_OrNoAmount_DoesNotPay()
    {
        Assert.IsFalse(GatewayPaymentService.PaysTheOrder(_transaction, Paid(149.98), out _));
        Assert.IsFalse(GatewayPaymentService.PaysTheOrder(_transaction, Paid(150, "USD"), out _));
        Assert.IsFalse(GatewayPaymentService.PaysTheOrder(_transaction,
            new GatewayStatusResult { Status = GatewayPaymentStatus.Successful }, out var problem));
        Assert.AreEqual("the provider did not report the amount collected", problem);
    }

    private sealed class TestClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
        public void Advance(TimeSpan by) => now += by;
    }
}
