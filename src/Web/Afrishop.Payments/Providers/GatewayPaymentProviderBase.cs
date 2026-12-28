using Afrishop.Payments.Domain;
using Afrishop.Payments.Gateways;
using Grand.Business.Core.Enums.Checkout;
using Grand.Business.Core.Interfaces.Checkout.Payments;
using Afrishop.Payments.Countries;
using Grand.Business.Core.Utilities.Checkout;
using Grand.Data;
using Grand.Domain.Orders;
using Grand.Domain.Payments;
using Grand.Infrastructure;

namespace Afrishop.Payments.Providers;

/// <summary>
///     GrandNode's payment method for any <see cref="IPaymentGateway" />. After the order is placed the buyer is sent
///     to the shared payment page (/payments/{gateway}/pay/{orderGuid}), which offers the gateway's channels (mobile
///     money, card, ...) and confirms the payment. A gateway plugin subclasses this and fills in names and settings.
/// </summary>
public abstract class GatewayPaymentProviderBase : IPaymentProvider
{
    private readonly IRepository<GatewayPaymentAttempt> _attempts;
    private readonly IContextAccessor _contextAccessor;
    private readonly IBuyerCountryService _buyerCountry;

    protected GatewayPaymentProviderBase(IPaymentGateway gateway, IContextAccessor contextAccessor,
        IRepository<GatewayPaymentAttempt> attempts, IBuyerCountryService buyerCountry)
    {
        Gateway = gateway;
        _contextAccessor = contextAccessor;
        _attempts = attempts;
        _buyerCountry = buyerCountry;
    }

    protected IPaymentGateway Gateway { get; }

    public string SystemName => Gateway.SystemName;
    public abstract string ConfigurationUrl { get; }
    public abstract string FriendlyName { get; }
    public abstract string GetFriendlyName(string languageId);
    public abstract int Priority { get; }
    public virtual IList<string> LimitedToStores => new List<string>();
    public virtual IList<string> LimitedToGroups => new List<string>();
    public abstract string LogoURL { get; }

    /// <summary>
    ///     The route of the short note shown when the method is chosen at checkout.
    /// </summary>
    public abstract Task<string> GetControllerRouteName();

    public abstract Task<string> Description();

    public PaymentMethodType PaymentMethodType => PaymentMethodType.Redirection;

    public static string PayPageUrl(string gatewaySystemName, Guid orderGuid) =>
        $"/payments/{Uri.EscapeDataString(gatewaySystemName)}/pay/{orderGuid}";

    public Task<PaymentTransaction?> InitPaymentTransaction() => Task.FromResult<PaymentTransaction?>(null);

    public Task<ProcessPaymentResult> ProcessPayment(PaymentTransaction paymentTransaction) =>
        Task.FromResult(new ProcessPaymentResult());

    public Task PostProcessPayment(PaymentTransaction paymentTransaction) => Task.CompletedTask;

    public Task<string> PostRedirectPayment(PaymentTransaction paymentTransaction) =>
        Task.FromResult(PayPageUrl(SystemName, paymentTransaction.OrderGuid));

    public virtual async Task<bool> HidePaymentMethod(IList<ShoppingCartItem> cart)
    {
        var currency = _contextAccessor.WorkContext.WorkingCurrency?.CurrencyCode ?? string.Empty;
        var country = await _buyerCountry.GetCountry(_contextAccessor.WorkContext.CurrentCustomer);
        var channels = await Gateway.GetChannels(_contextAccessor.StoreContext.CurrentStore?.Id, currency,
            country?.TwoLetterIsoCode?.ToLowerInvariant());
        return channels.Count == 0;
    }

    public virtual Task<double> GetAdditionalHandlingFee(IList<ShoppingCartItem> cart) => Task.FromResult(0.0);

    public Task<CapturePaymentResult> Capture(PaymentTransaction paymentTransaction)
    {
        var result = new CapturePaymentResult();
        result.AddError("Capture is not supported");
        return Task.FromResult(result);
    }

    public async Task<RefundPaymentResult> Refund(RefundPaymentRequest refundPaymentRequest)
    {
        var result = new RefundPaymentResult {
            NewTransactionStatus = refundPaymentRequest.IsPartialRefund
                ? TransactionStatus.PartiallyRefunded
                : TransactionStatus.Refunded
        };
        if (!Gateway.SupportsRefund)
        {
            result.AddError($"{Gateway.DisplayName} refunds are made in the provider's dashboard.");
            return result;
        }

        var transaction = refundPaymentRequest.PaymentTransaction;
        var paid = await _attempts.GetOneAsync(a => a.OrderGuid == transaction.OrderGuid && a.PaidOnUtc != null);
        if (paid == null)
        {
            result.AddError("No confirmed payment was found for this order.");
            return result;
        }

        var refund = await Gateway.Refund(transaction.StoreId, paid.Reference,
            refundPaymentRequest.IsPartialRefund ? refundPaymentRequest.AmountToRefund : null,
            transaction.CurrencyCode ?? paid.CurrencyCode);
        if (!refund.Success)
            result.AddError(refund.Error ?? "The refund failed.");
        return result;
    }

    public Task<VoidPaymentResult> Void(PaymentTransaction paymentTransaction)
    {
        var result = new VoidPaymentResult();
        result.AddError("Void is not supported");
        return Task.FromResult(result);
    }

    public Task CancelPayment(PaymentTransaction paymentTransaction) => Task.CompletedTask;

    /// <summary>
    ///     An unpaid order can be paid again from its page (a declined prompt, a closed tab).
    /// </summary>
    public Task<bool> CanRePostRedirectPayment(PaymentTransaction paymentTransaction)
    {
        ArgumentNullException.ThrowIfNull(paymentTransaction);
        return Task.FromResult(paymentTransaction.TransactionStatus is TransactionStatus.Pending
            or TransactionStatus.Authorized);
    }

    public Task<IList<string>> ValidatePaymentForm(IDictionary<string, string> model) =>
        Task.FromResult<IList<string>>(new List<string>());

    public Task<PaymentTransaction?> SavePaymentInfo(IDictionary<string, string> model) =>
        Task.FromResult<PaymentTransaction?>(null);

    public Task<bool> SupportCapture() => Task.FromResult(false);
    public Task<bool> SupportPartiallyRefund() => Task.FromResult(Gateway.SupportsRefund);
    public Task<bool> SupportRefund() => Task.FromResult(Gateway.SupportsRefund);
    public Task<bool> SupportVoid() => Task.FromResult(false);

    /// <summary>
    ///     Mobile money has no stored card to charge each cycle; recurring billing is not offered.
    /// </summary>
    public Task<bool> SupportRecurringPayment() => Task.FromResult(false);

    public Task<CancelRecurringPaymentResult> CancelRecurringPayment(RecurringPayment recurringPayment) =>
        Task.FromResult(new CancelRecurringPaymentResult());

    public Task<bool> SkipPaymentInfo() => Task.FromResult(false);
}
