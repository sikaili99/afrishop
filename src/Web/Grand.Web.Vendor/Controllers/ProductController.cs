using Grand.Business.Core.Interfaces.Catalog.Products;
using Grand.Business.Core.Interfaces.Common.Directory;
using Grand.Business.Core.Interfaces.Common.Localization;
using Grand.Domain.Catalog;
using Grand.Domain.Permissions;
using Grand.Web.AdminShared.Controllers;
using Grand.Web.AdminShared.Interfaces;
using Grand.Web.AdminShared.Models.Catalog;
using Grand.Web.Common.Filters;
using Grand.Web.Common.Localization;
using Grand.Web.Common.Security.Authorization;
using Grand.Web.Vendor.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Grand.Web.Vendor.Controllers;

[AutoValidateAntiforgeryToken]
[Area(Constants.AreaVendor)]
[AuthorizeVendor]
[AuthorizeMenu]
public class ProductController(
    IProductViewModelService productViewModelService,
    IProductAddPopupViewModelService productAddPopupViewModelService,
    IProductService productService,
    ILanguageService languageService,
    IRequestTranslationService translationService,
    IDateTimeService dateTimeService,
    IRequestPermissionService permissionService,
    IAdminDataScope<Product> scope)
    : BaseProductController(productViewModelService, productAddPopupViewModelService, productService, languageService, translationService,
        dateTimeService, permissionService, scope)
{
    [PermissionAuthorizeAction(PermissionActionName.Create)]
    public IActionResult Choose() => View(CreatorKindExtensions.Available);

    /// <summary>
    ///     The product form for the kind the creator picked
    /// </summary>
    [PermissionAuthorizeAction(PermissionActionName.Create)]
    public async Task<IActionResult> New(CreatorKind kind,
        [FromServices] IProductViewModelService viewModelService, [FromServices] ILanguageService languages)
    {
        if (!kind.IsAvailable()) return RedirectToAction(nameof(Choose));

        var model = new ProductModel { CreatorKind = (int)kind };
        await viewModelService.PrepareProductModel(model, null, true, true);
        await AddLocales(languages, model.Locales);
        return View("Create", model);
    }
}
