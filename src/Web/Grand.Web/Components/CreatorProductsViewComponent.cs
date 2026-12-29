using Grand.Mediator;
using Grand.Web.Common.Components;
using Grand.Web.Features.Models.Catalog;
using Microsoft.AspNetCore.Mvc;

namespace Grand.Web.Components;

public class CreatorProductsViewComponent : BaseViewComponent
{
    private readonly IMediator _mediator;

    public CreatorProductsViewComponent(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<IViewComponentResult> InvokeAsync(string productId, string? vendorId, string? vendorName,
        string? vendorSeName)
    {
        if (string.IsNullOrEmpty(vendorId)) return Content("");
        var products = await _mediator.Send(new GetCreatorProducts { VendorId = vendorId, ExcludeProductId = productId });
        if (!products.Any()) return Content("");

        ViewData["VendorName"] = vendorName;
        ViewData["VendorSeName"] = vendorSeName;
        return View(products);
    }
}
