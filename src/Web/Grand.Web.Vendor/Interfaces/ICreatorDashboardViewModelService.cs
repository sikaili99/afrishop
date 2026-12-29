using Grand.Web.Vendor.Models.Dashboard;

namespace Grand.Web.Vendor.Interfaces;

/// <summary>
///     What a creator sees first: what they earned, what sold and what to do next. Orders keep their amounts in
///     the currency they were paid in, so a creator selling in kwacha and dollars sees both.
/// </summary>
public interface ICreatorDashboardViewModelService
{
    Task<CreatorDashboardModel> PrepareDashboard(Domain.Vendors.Vendor vendor, int days);
}
