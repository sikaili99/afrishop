namespace Afrishop.Payments.Gateways;

/// <summary>
///     A payment gateway adapter: the only thing a gateway plugin (Lenco, DPO Pay, Flutterwave, ...) has to write.
///     The shared layer owns the checkout page, the order, polling, webhooks and reconciliation; the adapter only
///     talks to the provider's API.
/// </summary>
/// <remarks>
///     Register it in the plugin's StartupApplication with
///     <c>services.AddPaymentGateway&lt;MyGateway, MyPaymentProvider&gt;()</c>.
/// </remarks>
public interface IPaymentGateway
{
    /// <summary>
    ///     The system name of the plugin's payment provider, e.g. "Payments.Lenco". It ties the order's payment
    ///     method to this adapter and appears in the gateway's URLs.
    /// </summary>
    string SystemName { get; }

    /// <summary>
    ///     Display name shown to the buyer, e.g. "Lenco".
    /// </summary>
    string DisplayName { get; }

    /// <summary>
    ///     The channels the buyer can choose for this store, currency and buyer country, e.g. mobile money and card.
    ///     Empty hides the payment method at checkout (not configured, or the currency or country is not served).
    /// </summary>
    /// <param name="buyerCountryCode">
    ///     ISO 3166 alpha-2 country the buyer chose at sign-up, lower case (e.g. "zm"); null for guests.
    /// </param>
    Task<IReadOnlyList<PaymentChannelOption>> GetChannels(string? storeId, string currencyCode,
        string? buyerCountryCode);

    /// <summary>
    ///     Starts a payment. Mobile money usually answers <see cref="GatewayInitiationKind.AwaitingCustomer" /> (a PIN
    ///     prompt was sent to the phone); a hosted page answers <see cref="GatewayInitiationKind.Redirect" />; a
    ///     JavaScript checkout (popup) answers <see cref="GatewayInitiationKind.ClientWidget" />.
    /// </summary>
    Task<GatewayInitiationResult> Initiate(GatewayPaymentRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Submits a one-time password the provider asked for (<see cref="GatewayPaymentStatus.OtpRequired" />).
    ///     Gateways that never ask for one can return the current status.
    /// </summary>
    Task<GatewayStatusResult> SubmitOtp(string? storeId, string reference, string otp,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Asks the provider for the payment's current status. Must be safe to call repeatedly.
    /// </summary>
    Task<GatewayStatusResult> GetStatus(string? storeId, string reference, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Verifies and reads a webhook. Answer <see cref="GatewayWebhookResult.Invalid" /> for a bad signature and
    ///     <see cref="GatewayWebhookResult.Ignored" /> for events that are not about a payment. The shared layer never
    ///     trusts the webhook's status alone: it confirms with <see cref="GetStatus" /> before marking an order paid.
    /// </summary>
    Task<GatewayWebhookResult> ParseWebhook(GatewayWebhookRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Whether <see cref="Refund" /> is supported.
    /// </summary>
    bool SupportsRefund { get; }

    /// <summary>
    ///     Refunds a paid payment, fully (amount null) or partly.
    /// </summary>
    Task<GatewayRefundResult> Refund(string? storeId, string reference, double? amount, string currencyCode,
        CancellationToken cancellationToken = default);
}
