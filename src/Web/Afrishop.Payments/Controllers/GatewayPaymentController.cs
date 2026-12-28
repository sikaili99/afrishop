using Afrishop.Payments.Domain;
using Afrishop.Payments.Gateways;
using Afrishop.Payments.Infrastructure;
using Afrishop.Payments.Models;
using Afrishop.Payments.Services;
using Grand.Business.Core.Extensions;
using Grand.Business.Core.Interfaces.Checkout.Orders;
using Grand.Business.Core.Interfaces.Checkout.Payments;
using Afrishop.Payments.Countries;
using Grand.Domain.Orders;
using Grand.Domain.Payments;
using Grand.Infrastructure;
using Grand.Web.Common.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace Afrishop.Payments.Controllers;

/// <summary>
///     The one payment page every gateway shares: choose mobile money or card, approve, wait for confirmation.
///     Routes are registered in <see cref="PaymentsEndpointProvider" />.
/// </summary>
public class GatewayPaymentController : BasePaymentController
{
    private const string AttemptPlaceholder = "__ATTEMPT__";

    private readonly IContextAccessor _contextAccessor;
    private readonly IBuyerCountryService _buyerCountry;
    private readonly IOrderService _orderService;
    private readonly IGatewayPaymentService _payments;
    private readonly IPaymentTransactionService _paymentTransactionService;

    public GatewayPaymentController(
        IGatewayPaymentService payments,
        IOrderService orderService,
        IPaymentTransactionService paymentTransactionService,
        IContextAccessor contextAccessor,
        IBuyerCountryService buyerCountry)
    {
        _buyerCountry = buyerCountry;
        _payments = payments;
        _orderService = orderService;
        _paymentTransactionService = paymentTransactionService;
        _contextAccessor = contextAccessor;
    }

    [HttpGet]
    public async Task<IActionResult> Pay(string gateway, Guid orderGuid)
    {
        var (order, provider) = await Load(gateway, orderGuid);
        if (order == null || provider == null) return NotFound();
        if (order.PaymentStatusId == PaymentStatus.Paid)
            return RedirectToRoute("CheckoutCompleted", new { orderId = order.Id });

        var latest = await _payments.GetLatestAttempt(orderGuid);
        if (latest is { IsFinal: false, Channel: PaymentChannel.MobileMoney } &&
            latest.Status != GatewayPaymentStatus.NotFound &&
            DateTime.UtcNow - latest.CreatedOnUtc < TimeSpan.FromMinutes(3))
            return RedirectToRoute(PaymentRoutes.Waiting, new { gateway = provider.SystemName, attemptId = latest.Id });

        return View(PaymentViews.Pay, await BuildPayModel(order, provider, latest?.FailureReason));
    }

    [HttpPost]
    [AutoValidateAntiforgeryToken]
    public async Task<IActionResult> Pay(string gateway, Guid orderGuid, PayFormModel form)
    {
        var (order, provider) = await Load(gateway, orderGuid);
        if (order == null || provider == null) return NotFound();
        if (order.PaymentStatusId == PaymentStatus.Paid)
            return RedirectToRoute("CheckoutCompleted", new { orderId = order.Id });

        var transaction = await _paymentTransactionService.GetOrderByGuid(orderGuid);
        if (transaction == null) return NotFound();

        var host = _contextAccessor.StoreContext.CurrentHost.Url.TrimEnd('/');
        var outcome = await _payments.Start(provider, transaction, new StartPaymentInput(
            form.Channel, form.Phone, form.Operator, await BuyerIsoCode(),
            host + Url.RouteUrl(PaymentRoutes.Return, new { gateway = provider.SystemName, attemptId = AttemptPlaceholder }),
            host + Url.RouteUrl(PaymentRoutes.Webhook, new { gateway = provider.SystemName })));

        var result = outcome.Result;
        if (outcome.Attempt == null || result.Kind == GatewayInitiationKind.Failed)
        {
            var model = await BuildPayModel(order, provider, result.Error ?? "The payment could not be started.");
            model.Phone = form.Phone;
            model.SelectedOperator = form.Operator;
            model.SelectedChannel = form.Channel;
            return View(PaymentViews.Pay, model);
        }

        var attempt = outcome.Attempt;
        if (attempt.PaidOnUtc != null)
            return RedirectToRoute("CheckoutCompleted", new { orderId = order.Id });

        return result.Kind switch {
            GatewayInitiationKind.Redirect => Redirect(result.RedirectUrl!.Replace(AttemptPlaceholder, attempt.Id)),
            GatewayInitiationKind.ClientWidget => View(PaymentViews.Widget, new WidgetModel {
                Gateway = provider.SystemName,
                GatewayName = provider.DisplayName,
                AttemptId = attempt.Id,
                OrderGuid = order.OrderGuid,
                OrderCode = order.Code ?? order.OrderNumber.ToString(),
                AmountText = Money(attempt.Amount, attempt.CurrencyCode),
                Widget = result.Widget!
            }),
            _ => RedirectToRoute(PaymentRoutes.Waiting, new { gateway = provider.SystemName, attemptId = attempt.Id })
        };
    }

    [HttpGet]
    public async Task<IActionResult> Waiting(string gateway, string attemptId)
    {
        var (attempt, order, provider) = await LoadAttempt(gateway, attemptId);
        if (attempt == null || order == null || provider == null) return NotFound();
        if (attempt.PaidOnUtc != null || order.PaymentStatusId == PaymentStatus.Paid)
            return RedirectToRoute("CheckoutCompleted", new { orderId = order.Id });

        return View(PaymentViews.Waiting, new WaitingModel {
            Gateway = provider.SystemName,
            GatewayName = provider.DisplayName,
            AttemptId = attempt.Id,
            OrderGuid = order.OrderGuid,
            OrderCode = order.Code ?? order.OrderNumber.ToString(),
            AmountText = Money(attempt.Amount, attempt.CurrencyCode),
            Channel = attempt.Channel,
            PhoneMasked = attempt.PhoneMasked,
            Status = attempt.Status,
            FailureReason = attempt.FailureReason
        });
    }

    /// <summary>
    ///     Polled by the waiting page. Asks the provider at most every few seconds.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Status(string gateway, string attemptId)
    {
        var (attempt, order, _) = await LoadAttempt(gateway, attemptId);
        if (attempt == null || order == null) return NotFound();

        attempt = await _payments.Refresh(attempt);
        return Json(StatusJson(attempt, order));
    }

    [HttpPost]
    [AutoValidateAntiforgeryToken]
    public async Task<IActionResult> Otp(string gateway, string attemptId, string? otp)
    {
        var (attempt, order, _) = await LoadAttempt(gateway, attemptId);
        if (attempt == null || order == null) return NotFound();
        if (string.IsNullOrWhiteSpace(otp) || otp.Trim().Length > 12)
            return Json(new { status = "otp-required", message = "Enter the code you received." });

        await _payments.SubmitOtp(attempt, otp);
        return Json(StatusJson(attempt, order));
    }

    /// <summary>
    ///     A hosted payment page (or a closed card popup) sends the buyer back here.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Return(string gateway, string attemptId)
    {
        var (attempt, order, _) = await LoadAttempt(gateway, attemptId);
        if (attempt == null || order == null) return NotFound();

        attempt = await _payments.Refresh(attempt, true);
        if (attempt.PaidOnUtc != null)
            return RedirectToRoute("CheckoutCompleted", new { orderId = order.Id });
        return RedirectToRoute(PaymentRoutes.Waiting, new { gateway, attemptId });
    }

    /// <summary>
    ///     Provider callbacks. The body is read raw so the gateway can verify its signature.
    /// </summary>
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Webhook(string gateway, CancellationToken cancellationToken)
    {
        var provider = _payments.FindGateway(gateway);
        if (provider == null) return NotFound();

        using var buffer = new MemoryStream();
        await Request.Body.CopyToAsync(buffer, cancellationToken);
        var request = new GatewayWebhookRequest {
            Headers = Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString()),
            RawBody = buffer.ToArray(),
            StoreId = _contextAccessor.StoreContext.CurrentStore?.Id
        };

        return await _payments.HandleWebhook(provider, request, cancellationToken) ? Ok() : Unauthorized();
    }

    private object StatusJson(GatewayPaymentAttempt attempt, Order order)
    {
        if (attempt.PaidOnUtc != null)
            return new { status = "paid", redirect = Url.RouteUrl("CheckoutCompleted", new { orderId = order.Id }) };

        return attempt.Status switch {
            GatewayPaymentStatus.Failed => new {
                status = "failed",
                message = attempt.FailureReason ?? "The payment was not completed.",
                retry = Url.RouteUrl(PaymentRoutes.Pay, new { gateway = attempt.Gateway, orderGuid = attempt.OrderGuid })
            },
            GatewayPaymentStatus.OtpRequired => new { status = "otp-required" },
            //collected but not applied (an amount or currency mismatch): staff check it; the buyer is told it arrived
            GatewayPaymentStatus.Successful => new {
                status = "review",
                message = "Your payment was received and is being checked. You will get an email when the order is confirmed."
            },
            _ => new { status = "pending" }
        };
    }

    private async Task<PayModel> BuildPayModel(Order order, IPaymentGateway provider, string? error)
    {
        var transaction = await _paymentTransactionService.GetOrderByGuid(order.OrderGuid);
        var currency = transaction?.CurrencyCode ?? order.CustomerCurrencyCode ?? string.Empty;
        var amount = transaction?.AmountLeftToPay() ?? order.OrderTotal * order.CurrencyRate;
        var channels = await provider.GetChannels(order.StoreId, currency,
            await BuyerIsoCode());

        return new PayModel {
            Gateway = provider.SystemName,
            GatewayName = provider.DisplayName,
            OrderGuid = order.OrderGuid,
            OrderCode = order.Code ?? order.OrderNumber.ToString(),
            AmountText = Money(amount, currency),
            Channels = channels,
            Phone = order.BillingAddress?.PhoneNumber,
            SelectedChannel = channels.FirstOrDefault()?.Channel ?? PaymentChannel.MobileMoney,
            Error = error
        };
    }

    /// <summary>
    ///     The order, if it exists, is paid with this gateway and belongs to the visitor.
    /// </summary>
    private async Task<(Order? order, IPaymentGateway? provider)> Load(string gateway, Guid orderGuid)
    {
        var provider = _payments.FindGateway(gateway);
        if (provider == null) return (null, null);

        var order = await _orderService.GetOrderByGuid(orderGuid);
        if (order == null || order.Deleted || !IsVisitorsOrder(order) ||
            !string.Equals(order.PaymentMethodSystemName, provider.SystemName, StringComparison.OrdinalIgnoreCase))
            return (null, null);

        return (order, provider);
    }

    private async Task<(GatewayPaymentAttempt? attempt, Order? order, IPaymentGateway? provider)> LoadAttempt(
        string gateway, string attemptId)
    {
        var provider = _payments.FindGateway(gateway);
        var attempt = provider == null ? null : await _payments.GetAttempt(attemptId);
        if (attempt == null || !string.Equals(attempt.Gateway, provider!.SystemName, StringComparison.OrdinalIgnoreCase))
            return (null, null, null);

        var order = await _orderService.GetOrderByGuid(attempt.OrderGuid);
        return order != null && IsVisitorsOrder(order) ? (attempt, order, provider) : (null, null, null);
    }

    private bool IsVisitorsOrder(Order order) =>
        order.CustomerId == _contextAccessor.WorkContext.CurrentCustomer?.Id;

    private static string Money(double amount, string currency) => $"{currency} {amount:N2}";

    /// <summary>
    ///     The country the buyer pays from, as gateways expect it (ISO alpha-2, lower case).
    /// </summary>
    private async Task<string?> BuyerIsoCode() =>
        (await _buyerCountry.GetCountry(_contextAccessor.WorkContext.CurrentCustomer))?.TwoLetterIsoCode
        ?.ToLowerInvariant();
}
