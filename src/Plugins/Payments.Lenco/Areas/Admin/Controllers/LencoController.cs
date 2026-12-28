using Grand.Business.Core.Interfaces.Common.Configuration;
using Grand.Domain.Permissions;
using Grand.Web.Common.Controllers;
using Grand.Web.Common.Filters;
using Grand.Web.Common.Helpers;
using Grand.Web.Common.Localization;
using Grand.Web.Common.Security.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payments.Lenco.Models;

namespace Payments.Lenco.Areas.Admin.Controllers;

[AuthorizeAdmin]
[Area("Admin")]
[PermissionAuthorize(PermissionSystemName.PaymentMethods)]
public class LencoController : BasePaymentController
{
    private readonly IAdminStoreService _adminStoreService;
    private readonly IRequestPermissionService _permissionService;
    private readonly ISettingService _settingService;
    private readonly IRequestTranslationService _translationService;

    public LencoController(
        ISettingService settingService,
        IRequestTranslationService translationService,
        IRequestPermissionService permissionService,
        IAdminStoreService adminStoreService)
    {
        _settingService = settingService;
        _translationService = translationService;
        _permissionService = permissionService;
        _adminStoreService = adminStoreService;
    }

    public async Task<IActionResult> Configure()
    {
        if (!await _permissionService.Authorize(StandardPermission.ManagePaymentMethods))
            return AccessDeniedView();

        var storeScope = await _adminStoreService.GetActiveStore();
        var settings = await _settingService.LoadSetting<LencoPaymentSettings>(storeScope);

        return View(new ConfigurationModel {
            StoreScope = storeScope,
            Environment = settings.Environment,
            HasSecretKey = !string.IsNullOrWhiteSpace(settings.SecretKey),
            PublicKey = settings.PublicKey,
            Country = settings.Country,
            EnableMobileMoney = settings.EnableMobileMoney,
            EnableCard = settings.EnableCard,
            FeeBearer = settings.FeeBearer,
            Description = settings.Description,
            DisplayOrder = settings.DisplayOrder
        });
    }

    [HttpPost]
    [AutoValidateAntiforgeryToken]
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {
        if (!await _permissionService.Authorize(StandardPermission.ManagePaymentMethods))
            return AccessDeniedView();

        if (!ModelState.IsValid)
            return await Configure();

        var storeScope = await _adminStoreService.GetActiveStore();
        var settings = await _settingService.LoadSetting<LencoPaymentSettings>(storeScope);

        settings.Environment = model.Environment == "live" ? "live" : "sandbox";
        if (!string.IsNullOrWhiteSpace(model.SecretKey))
            settings.SecretKey = model.SecretKey.Trim();
        settings.PublicKey = model.PublicKey?.Trim();
        settings.Country = LencoDefaults.Countries.ContainsKey(model.Country) ? model.Country.ToLowerInvariant() : "zm";
        settings.EnableMobileMoney = model.EnableMobileMoney;
        settings.EnableCard = model.EnableCard;
        settings.FeeBearer = model.FeeBearer == "customer" ? "customer" : "merchant";
        settings.Description = model.Description;
        settings.DisplayOrder = model.DisplayOrder;

        await _settingService.SaveSetting(settings, storeScope);
        await _settingService.ClearCache();

        Success(_translationService.GetResource("Admin.Plugins.Saved"));
        return await Configure();
    }
}
