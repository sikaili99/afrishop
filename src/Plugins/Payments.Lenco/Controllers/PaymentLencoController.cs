using Grand.Web.Common.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace Payments.Lenco.Controllers;

public class PaymentLencoController(LencoPaymentSettings settings) : BasePaymentController
{
    /// <summary>
    ///     The note shown under the payment method at checkout.
    /// </summary>
    public IActionResult PaymentInfo() => View("PaymentInfo", (object)(settings.Description ?? string.Empty));
}
