using Grand.Infrastructure.Models;

namespace Grand.Web.Models.Checkout;

public class CheckoutCompletedModel : BaseModel
{
    public string? OrderId { get; set; }
    public int OrderNumber { get; set; }
    public string? OrderCode { get; set; }
    public IList<DownloadItem> Downloads { get; set; } = new List<DownloadItem>();
    public IList<DeliveryItem> Deliveries { get; set; } = new List<DeliveryItem>();

    public class DeliveryItem
    {
        public string? ProductName { get; set; }

        /// <summary>
        ///     What the creator gives the buyer, as HTML; null until the order is paid
        /// </summary>
        public string? ContentHtml { get; set; }
    }

    public class DownloadItem
    {
        public string? ProductName { get; set; }

        public Guid OrderItemGuid { get; set; }

        public bool HasFile { get; set; }

        /// <summary>
        ///     Whether the order lets the buyer download the file yet, usually once it is paid
        /// </summary>
        public bool DownloadAllowed { get; set; }
    }
}