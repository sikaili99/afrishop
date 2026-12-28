using Grand.Infrastructure.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Payments.Lenco;

/// <summary>
///     Only the checkout note is Lenco's own. The payment page, status, OTP and webhook routes are the shared
///     /payments/Payments.Lenco/... routes of Afrishop.Payments.
/// </summary>
public class EndpointProvider : IEndpointProvider
{
    public void RegisterEndpoint(IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapControllerRoute(LencoDefaults.PaymentInfoRoute,
            "Plugins/PaymentLenco/PaymentInfo",
            new { controller = "PaymentLenco", action = "PaymentInfo", area = "" });
    }

    public int Priority => 0;
}
