using System.Security.Cryptography;
using Afrishop.Payments.Domain;
using Afrishop.Payments.Gateways;
using Grand.Business.Core.Commands.Checkout.Orders;
using Grand.Business.Core.Extensions;
using Grand.Business.Core.Interfaces.Checkout.Payments;
using Grand.Business.Core.Queries.Checkout.Orders;
using Grand.Data;
using Grand.Domain.Payments;
using Grand.Mediator;
using Microsoft.Extensions.Logging;

namespace Afrishop.Payments.Services;

/// <summary>
///     What the buyer chose on the payment page.
/// </summary>
public sealed record StartPaymentInput(
    PaymentChannel Channel,
    string? Phone,
    string? Operator,
    string? CountryCode,
    string ReturnUrl,
    string WebhookUrl);

public sealed record StartPaymentOutcome(GatewayPaymentAttempt? Attempt, GatewayInitiationResult Result);

public interface IGatewayPaymentService
{
    IPaymentGateway? FindGateway(string systemName);

    /// <summary>
    ///     Starts a payment of what is left to pay on the order. Validates the input; never throws for bad input.
    /// </summary>
    Task<StartPaymentOutcome> Start(IPaymentGateway gateway, PaymentTransaction transaction, StartPaymentInput input,
        CancellationToken cancellationToken = default);

    Task<GatewayPaymentAttempt?> GetAttempt(string attemptId);

    /// <summary>
    ///     The newest attempt for an order, if any.
    /// </summary>
    Task<GatewayPaymentAttempt?> GetLatestAttempt(Guid orderGuid);

    /// <summary>
    ///     Asks the provider for the status (at most every few seconds unless forced) and applies it.
    /// </summary>
    Task<GatewayPaymentAttempt> Refresh(GatewayPaymentAttempt attempt, bool force = false,
        CancellationToken cancellationToken = default);

    Task<GatewayStatusResult> SubmitOtp(GatewayPaymentAttempt attempt, string otp,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Verifies a webhook and refreshes the payment it is about. False for a bad signature.
    /// </summary>
    Task<bool> HandleWebhook(IPaymentGateway gateway, GatewayWebhookRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Re-checks unfinished attempts: the safety net for missed webhooks and closed browser tabs.
    /// </summary>
    Task<int> Reconcile(CancellationToken cancellationToken = default);
}

public class GatewayPaymentService : IGatewayPaymentService
{
    /// <summary>
    ///     Polling from the payment page asks the provider at most this often.
    /// </summary>
    internal static readonly TimeSpan MinCheckInterval = TimeSpan.FromSeconds(4);

    /// <summary>
    ///     Reconciliation looks at attempts this old at most.
    /// </summary>
    internal static readonly TimeSpan ReconcileWindow = TimeSpan.FromHours(72);

    /// <summary>
    ///     An attempt the provider still has no outcome for after this long is closed as failed.
    /// </summary>
    internal static readonly TimeSpan AbandonAfter = TimeSpan.FromHours(24);

    /// <summary>
    ///     How long a request may hold the paid marking before another takes over
    /// </summary>
    internal static readonly TimeSpan ClaimTimeout = TimeSpan.FromMinutes(5);

    /// <summary>
    ///     A provider that rounds to the currency's minor unit may collect a cent less than the order total; anything
    ///     smaller than this is still a full payment.
    /// </summary>
    internal const double AmountTolerance = 0.01;

    private readonly IRepository<GatewayPaymentAttempt> _attempts;
    private readonly IEnumerable<IPaymentGateway> _gateways;
    private readonly ILogger<GatewayPaymentService> _logger;
    private readonly IMediator _mediator;
    private readonly IPaymentTransactionService _paymentTransactionService;
    private readonly TimeProvider _time;

    public GatewayPaymentService(
        IRepository<GatewayPaymentAttempt> attempts,
        IEnumerable<IPaymentGateway> gateways,
        IPaymentTransactionService paymentTransactionService,
        IMediator mediator,
        ILogger<GatewayPaymentService> logger,
        TimeProvider? time = null)
    {
        _attempts = attempts;
        _gateways = gateways;
        _paymentTransactionService = paymentTransactionService;
        _mediator = mediator;
        _logger = logger;
        _time = time ?? TimeProvider.System;
    }

    private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

    public IPaymentGateway? FindGateway(string systemName) =>
        _gateways.FirstOrDefault(g => string.Equals(g.SystemName, systemName, StringComparison.OrdinalIgnoreCase));

    public async Task<StartPaymentOutcome> Start(IPaymentGateway gateway, PaymentTransaction transaction,
        StartPaymentInput input, CancellationToken cancellationToken = default)
    {
        if (!string.Equals(transaction.PaymentMethodSystemName, gateway.SystemName, StringComparison.OrdinalIgnoreCase))
            return new StartPaymentOutcome(null, GatewayInitiationResult.Fail("This order is not paid with this method."));

        if (transaction.TransactionStatus is TransactionStatus.Paid or TransactionStatus.Refunded
            or TransactionStatus.PartiallyRefunded or TransactionStatus.Voided)
            return new StartPaymentOutcome(null, GatewayInitiationResult.Fail("This order is already paid or closed."));

        var amount = Math.Round(transaction.AmountLeftToPay(), 2);
        var currency = transaction.CurrencyCode ?? string.Empty;
        if (amount <= 0 || string.IsNullOrEmpty(currency))
            return new StartPaymentOutcome(null, GatewayInitiationResult.Fail("There is nothing left to pay."));

        var channels = await gateway.GetChannels(transaction.StoreId, currency, input.CountryCode);
        var channel = channels.FirstOrDefault(c => c.Channel == input.Channel);
        if (channel == null)
            return new StartPaymentOutcome(null, GatewayInitiationResult.Fail("This payment option is not available."));

        string? phone = null;
        if (input.Channel == PaymentChannel.MobileMoney)
        {
            var country = channel.CountryCode ?? input.CountryCode ?? string.Empty;
            phone = PhoneNumbers.Normalize(input.Phone, country);
            if (phone == null)
                return new StartPaymentOutcome(null, GatewayInitiationResult.Fail("Enter a valid mobile money number."));

            var op = channel.Operators?.FirstOrDefault(o =>
                string.Equals(o.Code, input.Operator, StringComparison.OrdinalIgnoreCase));
            if (op == null)
                return new StartPaymentOutcome(null, GatewayInitiationResult.Fail("Choose your mobile money network."));

            //a prompt sent to the wrong network never arrives; say so before charging anyone
            if (!string.IsNullOrEmpty(op.PhonePattern) &&
                !System.Text.RegularExpressions.Regex.IsMatch(phone, op.PhonePattern))
                return new StartPaymentOutcome(null,
                    GatewayInitiationResult.Fail($"This number is not on {op.Name}. Check the number or choose another network."));
        }

        //one payment at a time: a second prompt while the first is unanswered could charge twice
        var pending = await GetLatestAttempt(transaction.OrderGuid);
        if (pending is { IsFinal: false } && pending.Status != GatewayPaymentStatus.NotFound)
        {
            pending = await Refresh(pending, true, cancellationToken);
            if (pending.Status == GatewayPaymentStatus.Successful)
                return new StartPaymentOutcome(pending,
                    GatewayInitiationResult.Awaiting(null, pending.ProviderReference, GatewayPaymentStatus.Successful));
            if (!pending.IsFinal && pending.Channel == PaymentChannel.MobileMoney &&
                UtcNow - pending.CreatedOnUtc < TimeSpan.FromMinutes(3))
                return new StartPaymentOutcome(null,
                    GatewayInitiationResult.Fail("A payment request is already waiting on a phone. Approve it, or try again in a few minutes."));
        }

        var attempt = new GatewayPaymentAttempt {
            Gateway = gateway.SystemName,
            Reference = NewReference(),
            OrderGuid = transaction.OrderGuid,
            OrderCode = transaction.OrderCode,
            StoreId = transaction.StoreId,
            CustomerId = transaction.CustomerId,
            Channel = input.Channel,
            Operator = input.Operator?.ToLowerInvariant(),
            PhoneMasked = phone == null ? null : PhoneNumbers.Mask(phone),
            Amount = amount,
            CurrencyCode = currency,
            CreatedOnUtc = UtcNow
        };
        await _attempts.InsertAsync(attempt);

        GatewayInitiationResult result;
        try
        {
            result = await gateway.Initiate(new GatewayPaymentRequest {
                StoreId = transaction.StoreId ?? string.Empty,
                Reference = attempt.Reference,
                OrderGuid = transaction.OrderGuid,
                OrderCode = transaction.OrderCode ?? string.Empty,
                Amount = amount,
                CurrencyCode = currency,
                Channel = input.Channel,
                Phone = phone,
                Operator = attempt.Operator,
                CountryCode = (channel.CountryCode ?? input.CountryCode)?.ToLowerInvariant(),
                CustomerEmail = transaction.CustomerEmail,
                ReturnUrl = input.ReturnUrl,
                WebhookUrl = input.WebhookUrl
            }, cancellationToken);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "{Gateway}: starting payment {Reference} for order {OrderCode} failed",
                gateway.SystemName, attempt.Reference, transaction.OrderCode);
            result = GatewayInitiationResult.Fail("The payment could not be started. Please try again.");
        }

        attempt.ProviderReference = result.ProviderReference ?? attempt.ProviderReference;
        attempt.Status = result.Status;
        attempt.FailureReason = result.Error;
        attempt.UpdatedOnUtc = UtcNow;
        await _attempts.UpdateAsync(attempt);

        if (result.Status == GatewayPaymentStatus.Successful)
            await Refresh(attempt, true, cancellationToken);

        return new StartPaymentOutcome(attempt, result);
    }

    public Task<GatewayPaymentAttempt?> GetAttempt(string attemptId) => _attempts.GetByIdAsync(attemptId);

    public async Task<GatewayPaymentAttempt?> GetLatestAttempt(Guid orderGuid)
    {
        var query = _attempts.Table.Where(a => a.OrderGuid == orderGuid).OrderByDescending(a => a.CreatedOnUtc);
        return await _attempts.FirstOrDefaultAsync(query);
    }

    public async Task<GatewayPaymentAttempt> Refresh(GatewayPaymentAttempt attempt, bool force = false,
        CancellationToken cancellationToken = default)
    {
        if (attempt.Status == GatewayPaymentStatus.Successful && attempt.PaidOnUtc != null)
            return attempt;
        if (attempt.Status == GatewayPaymentStatus.Failed)
            return attempt;
        if (!force && attempt.LastCheckedOnUtc != null && UtcNow - attempt.LastCheckedOnUtc < MinCheckInterval)
            return attempt;

        var gateway = FindGateway(attempt.Gateway);
        if (gateway == null)
        {
            _logger.LogWarning("Payment {Reference}: gateway {Gateway} is not installed", attempt.Reference, attempt.Gateway);
            return attempt;
        }

        GatewayStatusResult status;
        try
        {
            status = await gateway.GetStatus(attempt.StoreId, attempt.Reference, cancellationToken);
        }
        catch (Exception e)
        {
            _logger.LogWarning(e, "{Gateway}: status check for {Reference} failed", attempt.Gateway, attempt.Reference);
            status = GatewayStatusResult.Unreachable("Status check failed");
        }

        attempt.LastCheckedOnUtc = UtcNow;
        attempt.StatusChecks++;
        await Apply(attempt, status);
        return attempt;
    }

    public async Task<GatewayStatusResult> SubmitOtp(GatewayPaymentAttempt attempt, string otp,
        CancellationToken cancellationToken = default)
    {
        var gateway = FindGateway(attempt.Gateway)
                      ?? throw new InvalidOperationException($"Gateway {attempt.Gateway} is not installed");
        var status = await gateway.SubmitOtp(attempt.StoreId, attempt.Reference, otp.Trim(), cancellationToken);
        attempt.LastCheckedOnUtc = UtcNow;
        await Apply(attempt, status);
        return status;
    }

    public async Task<bool> HandleWebhook(IPaymentGateway gateway, GatewayWebhookRequest request,
        CancellationToken cancellationToken = default)
    {
        var parsed = await gateway.ParseWebhook(request, cancellationToken);
        if (!parsed.IsValid)
        {
            _logger.LogWarning("{Gateway}: webhook with an invalid signature was rejected", gateway.SystemName);
            return false;
        }

        if (parsed.IsIgnored || string.IsNullOrEmpty(parsed.Reference))
            return true;

        var attempt = await _attempts.GetOneAsync(a => a.Reference == parsed.Reference && a.Gateway == gateway.SystemName);
        if (attempt == null)
        {
            //not one of ours (another app on the same provider account): acknowledge so it is not retried
            _logger.LogInformation("{Gateway}: webhook for unknown reference {Reference} ignored", gateway.SystemName,
                parsed.Reference);
            return true;
        }

        //the webhook only says "look again": the status is always confirmed with the provider
        await Refresh(attempt, true, cancellationToken);
        return true;
    }

    public async Task<int> Reconcile(CancellationToken cancellationToken = default)
    {
        var now = UtcNow;
        var since = now - ReconcileWindow;
        var quietSince = now - TimeSpan.FromMinutes(1);
        var query = _attempts.Table.Where(a =>
            a.CreatedOnUtc >= since &&
            (a.Status == GatewayPaymentStatus.Pending || a.Status == GatewayPaymentStatus.OtpRequired ||
             a.Status == GatewayPaymentStatus.NotFound ||
             (a.Status == GatewayPaymentStatus.Successful && a.PaidOnUtc == null)) &&
            (a.LastCheckedOnUtc == null || a.LastCheckedOnUtc < quietSince));
        var unfinished = await _attempts.ToListAsync(query, cancellationToken);

        var checkedCount = 0;
        foreach (var attempt in unfinished)
        {
            if (cancellationToken.IsCancellationRequested) break;
            if (attempt.Status == GatewayPaymentStatus.NotFound && now - attempt.CreatedOnUtc < TimeSpan.FromMinutes(10))
                continue;

            await Refresh(attempt, true, cancellationToken);
            checkedCount++;
        }

        return checkedCount;
    }

    /// <summary>
    ///     Records the provider's answer and, for a confirmed payment, marks the order paid.
    /// </summary>
    internal async Task Apply(GatewayPaymentAttempt attempt, GatewayStatusResult status)
    {
        attempt.UpdatedOnUtc = UtcNow;
        if (!string.IsNullOrEmpty(status.ProviderReference))
            attempt.ProviderReference = status.ProviderReference;

        if (status.TransientError)
        {
            await SaveStatus(attempt);
            return;
        }

        switch (status.Status)
        {
            case GatewayPaymentStatus.Successful:
                attempt.Status = GatewayPaymentStatus.Successful;
                attempt.FailureReason = null;
                await SaveStatus(attempt);
                await MarkOrderPaid(attempt, status);
                return;

            case GatewayPaymentStatus.Failed:
                attempt.Status = GatewayPaymentStatus.Failed;
                attempt.FailureReason = status.FailureReason ?? "The payment was not completed.";
                break;

            case GatewayPaymentStatus.NotFound:
                //a closed card popup never reaches the provider; close it once it is clearly abandoned
                attempt.Status = UtcNow - attempt.CreatedOnUtc >= AbandonAfter
                    ? GatewayPaymentStatus.Failed
                    : GatewayPaymentStatus.NotFound;
                if (attempt.Status == GatewayPaymentStatus.Failed)
                    attempt.FailureReason = "The payment was not completed.";
                break;

            default:
                attempt.Status = status.Status;
                if (UtcNow - attempt.CreatedOnUtc >= AbandonAfter)
                {
                    attempt.Status = GatewayPaymentStatus.Failed;
                    attempt.FailureReason = "The payment was not confirmed in time.";
                }

                break;
        }

        await SaveStatus(attempt);
    }

    /// <summary>
    ///     Writes only the fields the status check owns: requests checking the same attempt at once never undo the
    ///     paid marking another one made
    /// </summary>
    private Task SaveStatus(GatewayPaymentAttempt attempt) => _attempts.UpdateOneAsync(a => a.Id == attempt.Id,
        UpdateBuilder<GatewayPaymentAttempt>.Create()
            .Set(a => a.Status, attempt.Status)
            .Set(a => a.FailureReason, attempt.FailureReason)
            .Set(a => a.ProviderReference, attempt.ProviderReference)
            .Set(a => a.LastCheckedOnUtc, attempt.LastCheckedOnUtc)
            .Set(a => a.StatusChecks, attempt.StatusChecks)
            .Set(a => a.UpdatedOnUtc, attempt.UpdatedOnUtc));

    /// <summary>
    ///     Takes the right to mark the order paid. A claim left by a request that died is taken over after a while
    /// </summary>
    private async Task<bool> ClaimPaid(GatewayPaymentAttempt attempt)
    {
        var claim = Guid.NewGuid().ToString("N");
        var staleBefore = UtcNow - ClaimTimeout;
        await _attempts.UpdateOneAsync(
            a => a.Id == attempt.Id && a.PaidOnUtc == null &&
                 (a.PaidClaim == null || a.PaidClaimedOnUtc < staleBefore),
            UpdateBuilder<GatewayPaymentAttempt>.Create()
                .Set(a => a.PaidClaim, claim)
                .Set(a => a.PaidClaimedOnUtc, UtcNow));

        var stored = await _attempts.GetByIdAsync(attempt.Id);
        attempt.PaidOnUtc = stored?.PaidOnUtc;
        return stored?.PaidClaim == claim && stored.PaidOnUtc == null;
    }

    private Task SetPaid(GatewayPaymentAttempt attempt, DateTime paidOnUtc)
    {
        attempt.PaidOnUtc = paidOnUtc;
        return _attempts.UpdateOneAsync(a => a.Id == attempt.Id,
            UpdateBuilder<GatewayPaymentAttempt>.Create().Set(a => a.PaidOnUtc, paidOnUtc));
    }

    private Task ReleaseClaim(GatewayPaymentAttempt attempt) => _attempts.UpdateOneAsync(a => a.Id == attempt.Id,
        UpdateBuilder<GatewayPaymentAttempt>.Create().Set(a => a.PaidClaim, (string?)null));

    private async Task MarkOrderPaid(GatewayPaymentAttempt attempt, GatewayStatusResult status)
    {
        if (attempt.PaidOnUtc != null) return;

        var transaction = await _paymentTransactionService.GetOrderByGuid(attempt.OrderGuid);
        if (transaction == null)
        {
            _logger.LogError("Payment {Reference}: order {OrderGuid} has no payment transaction", attempt.Reference,
                attempt.OrderGuid);
            return;
        }

        if (!string.Equals(transaction.PaymentMethodSystemName, attempt.Gateway, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogError("Payment {Reference}: order {OrderCode} is paid with {Method}, not {Gateway}; staff must check",
                attempt.Reference, transaction.OrderCode, transaction.PaymentMethodSystemName, attempt.Gateway);
            return;
        }

        if (!PaysTheOrder(transaction, status, out var problem))
        {
            _logger.LogError("Payment {Reference} for order {OrderCode} not applied: {Problem}", attempt.Reference,
                transaction.OrderCode, problem);
            return;
        }

        if (!await ClaimPaid(attempt))
            return;

        try
        {
            if (!await _mediator.Send(new CanMarkPaymentTransactionAsPaidQuery { PaymentTransaction = transaction }))
            {
                if (transaction.TransactionStatus == TransactionStatus.Paid)
                    await SetPaid(attempt, UtcNow);
                else
                {
                    _logger.LogWarning("Payment {Reference}: order {OrderCode} cannot be marked paid (status {Status})",
                        attempt.Reference, transaction.OrderCode, transaction.TransactionStatus);
                    await ReleaseClaim(attempt);
                }
                return;
            }

            transaction.AuthorizationTransactionId = attempt.ProviderReference ?? attempt.Reference;
            await _mediator.Send(new MarkAsPaidCommand {
                PaymentTransaction = transaction,
                CreatedBy = attempt.Gateway,
                Amount = status.Amount,
                Reference = attempt.ProviderReference ?? attempt.Reference,
                Note = $"{attempt.Channel} payment {attempt.Reference} confirmed by {attempt.Gateway}"
            });
        }
        catch
        {
            await ReleaseClaim(attempt);
            throw;
        }

        await SetPaid(attempt, UtcNow);
        _logger.LogInformation("Order {OrderCode} paid by {Gateway} payment {Reference}", transaction.OrderCode,
            attempt.Gateway, attempt.Reference);
    }

    /// <summary>
    ///     A payment pays the order only in the order's currency and for at least what is left to pay: a smaller
    ///     amount (edited on the provider's side) leaves the order unpaid for staff to check.
    /// </summary>
    internal static bool PaysTheOrder(PaymentTransaction transaction, GatewayStatusResult status, out string problem)
    {
        if (status.Amount is not { } paid)
        {
            problem = "the provider did not report the amount collected";
            return false;
        }

        if (!string.IsNullOrEmpty(status.CurrencyCode) &&
            !string.Equals(status.CurrencyCode, transaction.CurrencyCode, StringComparison.OrdinalIgnoreCase))
        {
            problem = $"collected in {status.CurrencyCode}, the order is in {transaction.CurrencyCode}";
            return false;
        }

        var due = Math.Round(transaction.AmountLeftToPay(), 2);
        if (paid + AmountTolerance < due)
        {
            problem = $"collected {paid:0.00} of {due:0.00}";
            return false;
        }

        problem = string.Empty;
        return true;
    }

    /// <summary>
    ///     Unique, unguessable, and short enough for every provider (DPO allows 50, most 64).
    /// </summary>
    internal static string NewReference() =>
        "AFS-" + DateTime.UtcNow.ToString("yyMMdd") + "-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
}
