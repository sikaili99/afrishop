using Grand.Mediator;
using Grand.Web.Models.Catalog;

namespace Grand.Web.Features.Models.Catalog;

/// <summary>
///     The creator's other products, shown under the one being viewed
/// </summary>
public class GetCreatorProducts : IRequest<IList<ProductOverviewModel>>
{
    public required string VendorId { get; init; }
    public required string ExcludeProductId { get; init; }
    public int Count { get; init; } = 4;
}
