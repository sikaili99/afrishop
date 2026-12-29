using Grand.Business.Core.Interfaces.Common.Directory;
using Grand.Web.AdminShared.Controllers;
using Grand.Web.Common.Filters;
using Grand.Infrastructure;
using Grand.Web.AdminShared.Extensions;
using Grand.Web.Vendor.Extensions;
using Grand.Web.Vendor.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Grand.Web.Common.Localization;

namespace Grand.Web.Vendor.Controllers;

[AutoValidateAntiforgeryToken]
[Area(Constants.AreaVendor)]
[AuthorizeVendor]
[AuthorizeMenu]
public class HomeController : BaseHomeController
{
    #region Ctor

    public HomeController(
        ICountryService countryService,
        IRequestTranslationService translationService,
        ILogger<HomeController> logger,
        IContextAccessor contextAccessor,
        ICreatorDashboardViewModelService dashboardViewModelService)
        : base(countryService, translationService)
    {
        _logger = logger;
        _contextAccessor = contextAccessor;
        _dashboardViewModelService = dashboardViewModelService;
    }

    #endregion

    #region Fields

    private readonly ILogger<HomeController> _logger;
    private readonly IContextAccessor _contextAccessor;
    private readonly ICreatorDashboardViewModelService _dashboardViewModelService;

    private static readonly int[] Periods = [7, 30, 90];

    #endregion

    #region Methods

    protected override string SelectStateResourceKey => "Vendor.Address.SelectState";
    protected override string LogoutRouteName => "VendorLogin";

    public async Task<IActionResult> Index(int days = 30)
    {
        if (!Periods.Contains(days)) days = 30;
        var model = await _dashboardViewModelService.PrepareDashboard(_contextAccessor.WorkContext.PanelVendor(), days);
        return View(model);
    }

    public IActionResult Statistics()
    {
        return View();
    }

    public IActionResult AccessDenied()
    {
        _logger.LogInformation("Access denied");
        return View();
    }

    #endregion
}
