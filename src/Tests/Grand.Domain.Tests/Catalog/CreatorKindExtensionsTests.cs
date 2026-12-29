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

    [TestMethod]
    public void EveryKindHasAProfile()
    {
        foreach (var kind in Enum.GetValues<CreatorKind>())
            Assert.AreEqual(kind, kind.Profile().Kind);
    }

    [TestMethod]
    public void OnlyKindsWithWhatTheyDeliverBuiltCanBePicked()
    {
        CollectionAssert.AreEqual(new[] { CreatorKind.File, CreatorKind.Content },
            CreatorKindExtensions.Available.ToArray());
        Assert.IsFalse(CreatorKind.Physical.IsAvailable());
        Assert.IsFalse(((CreatorKind)999).IsAvailable());
    }
}
