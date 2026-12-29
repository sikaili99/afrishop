using Afrishop.Payments.Gateways;
using Grand.Domain;

namespace Afrishop.Payments.Domain;

/// <summary>
///     One try to pay an order through a gateway. An order can have several (a declined mobile money prompt, then a
///     card); at most one ends Successful. Stored in its own collection, so the core order model is untouched.
/// </summary>
public class GatewayPaymentAttempt : BaseEntity
{
    /// <summary>
    ///     The provider system name, e.g. "Payments.Lenco".
    /// </summary>
    public string Gateway { get; set; } = null!;

    /// <summary>
    ///     Our unique reference sent to the provider; webhooks and status checks find the attempt by it.
    /// </summary>
    public string Reference { get; set; } = null!;

    public string? ProviderReference { get; set; }

    public Guid OrderGuid { get; set; }
    public string? OrderCode { get; set; }
    public string? StoreId { get; set; }
    public string? CustomerId { get; set; }

    public PaymentChannel Channel { get; set; }

    /// <summary>
    ///     Mobile money: the operator code.
    /// </summary>
    public string? Operator { get; set; }

    /// <summary>
    ///     Mobile money: the phone, masked (only the last 3 digits), for support without storing the number.
    /// </summary>
    public string? PhoneMasked { get; set; }

    /// <summary>
    ///     Asked for, in major units.
    /// </summary>
    public double Amount { get; set; }

    public string CurrencyCode { get; set; } = null!;

    public GatewayPaymentStatus Status { get; set; } = GatewayPaymentStatus.Pending;
    public string? FailureReason { get; set; }

    /// <summary>
    ///     When the provider was last asked for the status (polling and reconciliation).
    /// </summary>
    public DateTime? LastCheckedOnUtc { get; set; }

    public int StatusChecks { get; set; }

    /// <summary>
    ///     Set once the order was marked paid by this attempt.
    /// </summary>
    public DateTime? PaidOnUtc { get; set; }

    /// <summary>
    ///     Held by the one request marking the order paid, so a webhook and a status check arriving together pay it once
    /// </summary>
    public string? PaidClaim { get; set; }

    public DateTime? PaidClaimedOnUtc { get; set; }

    public bool IsFinal => Status is GatewayPaymentStatus.Successful or GatewayPaymentStatus.Failed
        or GatewayPaymentStatus.NotFound;
}
