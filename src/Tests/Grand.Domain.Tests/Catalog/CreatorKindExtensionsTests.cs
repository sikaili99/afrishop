using Grand.Domain.Catalog;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Grand.Domain.Tests.Catalog;

[TestClass]
public class CreatorKindExtensionsTests
{
    [TestMethod]
    [DataRow(CreatorKind.File, true, false)]
    [DataRow(CreatorKind.Content, false, false)]
    [DataRow(CreatorKind.Physical, false, true)]
    public void ApplyCreatorKind_SetsDownloadAndShipping(CreatorKind kind, bool download, bool shipped)
    {
        var product = new Product { CreatorKind = kind, IsDownload = !download, IsShipEnabled = !shipped };

        product.ApplyCreatorKind();

        Assert.AreEqual(download, product.IsDownload);
        Assert.AreEqual(shipped, product.IsShipEnabled);
    }
}
