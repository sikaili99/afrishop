using Grand.Business.Core.Extensions;
using Grand.Business.Core.Interfaces.Catalog.Products;
using Grand.Business.Core.Interfaces.Customers;
using Grand.Business.Core.Interfaces.Storage;
using Grand.Infrastructure;
using Grand.Mediator;
using Grand.Web.Common.Extensions;
using Grand.Web.Features.Models.Catalog;
using Grand.Web.Features.Models.Products;
using Grand.Web.Models.Catalog;

namespace Grand.Web.Features.Handlers.Catalog;

/// <summary>
///     Picks the creator with the most products as the live store preview
/// </summary>
public class GetCreatorShowcaseHandler : IRequestHandler<GetCreatorShowcase, CreatorShowcaseModel>
{
    private const int CandidateCount = 12;

    private readonly IContextAccessor _contextAccessor;
    private readonly IMediator _mediator;
    private readonly IPictureService _pictureService;
    private readonly IProductService _productService;
    private readonly IVendorService _vendorService;

    public GetCreatorShowcaseHandler(IVendorService vendorService, IProductService productService,
        IPictureService pictureService, IMediator mediator, IContextAccessor contextAccessor)
    {
        _vendorService = vendorService;
        _productService = productService;
        _pictureService = pictureService;
        _mediator = mediator;
        _contextAccessor = contextAccessor;
    }

    public async Task<CreatorShowcaseModel> Handle(GetCreatorShowcase request, CancellationToken cancellationToken)
    {
        var vendors = await _vendorService.GetAllVendors(pageSize: CandidateCount);
        var model = new CreatorShowcaseModel { CreatorCount = vendors.TotalCount };
        foreach (var vendor in vendors.Take(request.AvatarCount))
            model.Creators.Add(await Card(vendor));

        Domain.Vendors.Vendor? featured = null;
        var featuredTotal = 0;
        IList<Domain.Catalog.Product> products = [];
        foreach (var vendor in vendors)
        {
            var (found, _) = await _productService.SearchProducts(_contextAccessor.CatalogAccess(),
                pageSize: request.ProductCount, vendorId: vendor.Id, visibleIndividuallyOnly: true);
            if (found.TotalCount <= featuredTotal) continue;
            featured = vendor;
            featuredTotal = found.TotalCount;
            products = found;
        }

        if (featured == null) return model;

        model.Featured = await Card(featured);
        model.Products = (await _mediator.Send(new GetProductOverview { Products = products },
            cancellationToken)).ToList();
        return model;
    }

    private async Task<CreatorCardModel> Card(Domain.Vendors.Vendor vendor)
    {
        var languageId = _contextAccessor.WorkContext.WorkingLanguage.Id;
        return new CreatorCardModel {
            Name = vendor.GetTranslation(x => x.Name, languageId) ?? "",
            SeName = vendor.SeName ?? "",
            Description = vendor.GetTranslation(x => x.Description, languageId),
            PictureUrl = string.IsNullOrEmpty(vendor.PictureId)
                ? null
                : await _pictureService.GetPictureUrl(vendor.PictureId, 160, false)
        };
    }
}
