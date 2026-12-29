using Grand.Business.Core.Interfaces.Catalog.Products;
using Grand.Infrastructure;
using Grand.Mediator;
using Grand.Web.Common.Extensions;
using Grand.Web.Features.Models.Catalog;
using Grand.Web.Features.Models.Products;
using Grand.Web.Models.Catalog;

namespace Grand.Web.Features.Handlers.Catalog;

public class GetCreatorProductsHandler : IRequestHandler<GetCreatorProducts, IList<ProductOverviewModel>>
{
    private readonly IContextAccessor _contextAccessor;
    private readonly IMediator _mediator;
    private readonly IProductService _productService;

    public GetCreatorProductsHandler(IProductService productService, IMediator mediator,
        IContextAccessor contextAccessor)
    {
        _productService = productService;
        _mediator = mediator;
        _contextAccessor = contextAccessor;
    }

    public async Task<IList<ProductOverviewModel>> Handle(GetCreatorProducts request,
        CancellationToken cancellationToken)
    {
        //one more than shown, so the product being viewed can be dropped and still fill the row
        var (found, _) = await _productService.SearchProducts(_contextAccessor.CatalogAccess(),
            pageSize: request.Count + 1, vendorId: request.VendorId, visibleIndividuallyOnly: true);
        var products = found.Where(x => x.Id != request.ExcludeProductId).Take(request.Count).ToList();
        if (products.Count == 0) return [];

        return (await _mediator.Send(new GetProductOverview { Products = products }, cancellationToken)).ToList();
    }
}
