using Grand.Infrastructure.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Afrishop.Payments.Infrastructure;

/// <summary>
///     Route names of the shared payment pages.
/// </summary>
public static class PaymentRoutes
{
    public const string Pay = "Afrishop.Payments.Pay";
    public const string Waiting = "Afrishop.Payments.Waiting";
    public const string Status = "Afrishop.Payments.Status";
    public const string Otp = "Afrishop.Payments.Otp";
    public const string Return = "Afrishop.Payments.Return";
    public const string Webhook = "Afrishop.Payments.Webhook";
    public const string ChangeCountry = "Afrishop.ChangeCountry";
}

/// <summary>
///     The shared views, by path: they live in this library, not in a theme.
/// </summary>
public static class PaymentViews
{
    public const string Pay = "~/Views/GatewayPayment/Pay.cshtml";
    public const string Waiting = "~/Views/GatewayPayment/Waiting.cshtml";
    public const string Widget = "~/Views/GatewayPayment/Widget.cshtml";
}

/// <summary>
///     /payments/{gateway}/... for every gateway plugin. {gateway} is the provider's system name, e.g.
///     /payments/Payments.Lenco/webhook is the URL to register in the Lenco dashboard.
/// </summary>
public class PaymentsEndpointProvider : IEndpointProvider
{
    public void RegisterEndpoint(IEndpointRouteBuilder endpointRouteBuilder)
    {
        Map(endpointRouteBuilder, PaymentRoutes.Pay, "payments/{gateway}/pay/{orderGuid:guid}", "Pay");
        Map(endpointRouteBuilder, PaymentRoutes.Waiting, "payments/{gateway}/wait/{attemptId}", "Waiting");
        Map(endpointRouteBuilder, PaymentRoutes.Status, "payments/{gateway}/status/{attemptId}", "Status");
        Map(endpointRouteBuilder, PaymentRoutes.Otp, "payments/{gateway}/otp/{attemptId}", "Otp");
        Map(endpointRouteBuilder, PaymentRoutes.Return, "payments/{gateway}/return/{attemptId}", "Return");
        Map(endpointRouteBuilder, PaymentRoutes.Webhook, "payments/{gateway}/webhook", "Webhook");

        endpointRouteBuilder.MapControllerRoute(PaymentRoutes.ChangeCountry, "changecountry/{isoCode}",
            new { controller = "BuyerCountry", action = "SetCountry", area = "" });
    }

    public int Priority => 0;

    private static void Map(IEndpointRouteBuilder builder, string name, string pattern, string action) =>
        builder.MapControllerRoute(name, pattern, new { controller = "GatewayPayment", action, area = "" });
}
