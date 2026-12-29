using Grand.Mediator;
using Grand.Web.Models.Catalog;

namespace Grand.Web.Features.Models.Catalog;

public class GetCreatorShowcase : IRequest<CreatorShowcaseModel>
{
    public int ProductCount { get; set; } = 6;
    public int AvatarCount { get; set; } = 5;
}
