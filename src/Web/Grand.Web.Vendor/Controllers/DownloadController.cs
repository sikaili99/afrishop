using Grand.Business.Core.Interfaces.Catalog.Products;
using Grand.Business.Core.Interfaces.Storage;
using Grand.Domain.Catalog;
using Grand.Domain.Media;
using Grand.Domain.Permissions;
using Grand.Infrastructure;
using Grand.Web.AdminShared.Interfaces;
using Grand.Web.Common.Extensions;
using Grand.Web.Common.Security.Authorization;
using Grand.Web.Vendor.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Grand.Web.Vendor.Controllers;

/// <summary>
///     The files a creator sells: uploaded to, and read back from, a product of their own only
/// </summary>
[PermissionAuthorize(PermissionSystemName.Products)]
public class DownloadController(
    IDownloadService downloadService,
    IProductService productService,
    IAdminDataScope<Product> scope,
    IContextAccessor contextAccessor) : BaseVendorController
{
    public const long MaxFileSize = 200L * 1024 * 1024;

    private async Task<bool> OwnsProduct(DownloadType downloadType, string? productId)
    {
        if (downloadType != DownloadType.Product || string.IsNullOrEmpty(productId))
            return false;
        var product = await productService.GetProductById(productId, true);
        return product != null && await scope.HasAccess(product);
    }

    public async Task<IActionResult> DownloadFile(Guid downloadGuid)
    {
        var download = await downloadService.GetDownloadByGuid(downloadGuid);
        if (download == null || !await OwnsProduct(download.DownloadType, download.ReferenceId))
            return NotFound();

        if (download.UseDownloadUrl)
            return string.IsNullOrEmpty(download.DownloadUrl) ? NotFound() : Redirect(download.DownloadUrl);

        if (download.DownloadBinary == null)
            return NotFound();

        var fileName = !string.IsNullOrWhiteSpace(download.Filename) ? download.Filename : download.Id;
        var contentType = !string.IsNullOrWhiteSpace(download.ContentType)
            ? download.ContentType
            : "application/octet-stream";
        return new FileContentResult(download.DownloadBinary, contentType) {
            FileDownloadName = fileName + download.Extension
        };
    }

    [HttpPost]
    [RequestSizeLimit(MaxFileSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxFileSize)]
    public async Task<IActionResult> AsyncUpload(IFormFile? file, DownloadType downloadType = DownloadType.None,
        string referenceId = "")
    {
        if (file == null || file.Length == 0)
            return Json(new { success = false, message = "No file uploaded" });

        if (file.Length > MaxFileSize)
            return Json(new { success = false, message = "The file is larger than 200 MB" });

        if (!await OwnsProduct(downloadType, referenceId))
            return Json(new { success = false, message = "Save the product before adding its file" });

        var download = new Download {
            DownloadGuid = Guid.NewGuid(),
            CustomerId = contextAccessor.WorkContext.CurrentCustomer.Id,
            UseDownloadUrl = false,
            DownloadUrl = "",
            DownloadBinary = file.GetDownloadBits(),
            ContentType = file.ContentType,
            Filename = Path.GetFileNameWithoutExtension(file.FileName),
            Extension = Path.GetExtension(file.FileName),
            DownloadType = downloadType,
            ReferenceId = referenceId
        };
        await downloadService.InsertDownload(download);

        return Json(new {
            success = true,
            downloadId = download.Id,
            downloadUrl = Url.Action("DownloadFile", new { downloadGuid = download.DownloadGuid, area = Constants.AreaVendor })
        });
    }
}
