using Grand.Infrastructure.Models;

namespace Grand.Web.Models.Checkout;

public class CheckoutCompletedModel : BaseModel
{
    public string? OrderId { get; set; }
    public int OrderNumber { get; set; }
    public string? OrderCode { get; set; }
    public IList<DownloadItem> Downloads { get; set; } = new List<DownloadItem>();

    public class DownloadItem
    {
        public string? ProductName { get; set; }

        /// <summary>
        ///     Null until the order allows the download, usually once it is paid
        /// </summary>
        public string? DownloadUrl { get; set; }

        public bool HasFile { get; set; }
    }
}