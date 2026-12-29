using Grand.Mediator;
using Grand.Web.Common.Components;
using Grand.Web.Features.Models.Catalog;
using Microsoft.AspNetCore.Mvc;

namespace Grand.Web.Components;

public class CreatorShowcaseViewComponent : BaseViewComponent
{
    private readonly IMediator _mediator;

    public CreatorShowcaseViewComponent(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var model = await _mediator.Send(new GetCreatorShowcase());
        return model.Featured == null ? Content("") : View(model);
    }
}
