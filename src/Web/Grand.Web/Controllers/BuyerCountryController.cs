using Grand.Infrastructure;
using Grand.Web.Common.Countries;
using Grand.Web.Common.Controllers;
using Grand.Web.Common.Filters;
using Microsoft.AspNetCore.Mvc;

namespace Grand.Web.Controllers;

/// <summary>
///     The country selector in the header and at checkout. Works like GrandNode's currency selector.
/// </summary>
public class BuyerCountryController : BasePublicController
{
    private readonly IBuyerCountryService _buyerCountry;
    private readonly IContextAccessor _contextAccessor;

    public BuyerCountryController(IBuyerCountryService buyerCountry, IContextAccessor contextAccessor)
    {
        _buyerCountry = buyerCountry;
        _contextAccessor = contextAccessor;
    }

    [DenySystemAccount]
    [PublicStore(true)]
    [HttpGet]
    [PersistGuestCustomer]
    public async Task<IActionResult> SetCountry(string isoCode, string returnUrl = "")
    {
        await _buyerCountry.SetCountry(_contextAccessor.WorkContext.CurrentCustomer, isoCode);

        //prevent open redirection attack
        if (!Url.IsLocalUrl(returnUrl))
            returnUrl = Url.RouteUrl("HomePage") ?? "/";

        return Redirect(returnUrl);
    }
}
