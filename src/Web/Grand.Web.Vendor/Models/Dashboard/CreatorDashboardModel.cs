namespace Grand.Web.Vendor.Models.Dashboard;

public class CreatorDashboardModel
{
    public string VendorName { get; set; } = "";
    public string? PageUrl { get; set; }
    public int Days { get; set; }

    /// <summary>
    ///     Earnings of the period, one line per currency the creator was paid in
    /// </summary>
    public IList<string> Earnings { get; set; } = new List<string>();

    public int SalesCount { get; set; }
    public int OrdersCount { get; set; }
    public int ProductsCount { get; set; }
    public int PublishedProductsCount { get; set; }
    public bool HasDescription { get; set; }
    public bool HasPicture { get; set; }
    public bool HasEverSold { get; set; }

    public IList<TopProduct> TopProducts { get; set; } = new List<TopProduct>();
    public IList<RecentSale> RecentSales { get; set; } = new List<RecentSale>();

    public class TopProduct
    {
        public string ProductId { get; set; } = "";
        public string Name { get; set; } = "";
        public int Quantity { get; set; }
        public string Earnings { get; set; } = "";
    }

    public class RecentSale
    {
        public string OrderId { get; set; } = "";
        public string? OrderCode { get; set; }
        public DateTime CreatedOn { get; set; }
        public string Products { get; set; } = "";
        public string Amount { get; set; } = "";
    }
}
