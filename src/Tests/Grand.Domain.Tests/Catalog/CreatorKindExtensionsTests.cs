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
        CollectionAssert.AreEqual(new[] { CreatorKind.File, CreatorKind.Content, CreatorKind.Physical },
            CreatorKindExtensions.Available.ToArray());
        Assert.IsFalse(CreatorKind.Course.IsAvailable());
        Assert.IsFalse(((CreatorKind)999).IsAvailable());
    }

    [TestMethod]
    [DataRow(CreatorKind.Content, false, false, ProductType.SimpleProduct, CreatorKind.Content)]
    [DataRow(CreatorKind.File, true, false, ProductType.SimpleProduct, CreatorKind.File)]
    [DataRow(CreatorKind.File, false, true, ProductType.SimpleProduct, CreatorKind.Physical)]
    [DataRow(CreatorKind.File, false, false, ProductType.GroupedProduct, CreatorKind.Physical)]
    public void ShownKind_TellsWhatAProductIs(CreatorKind kind, bool download, bool shipped, ProductType type,
        CreatorKind expected)
    {
        var product = new Product { CreatorKind = kind, IsDownload = download, IsShipEnabled = shipped, ProductTypeId = type };

        Assert.AreEqual(expected, product.ShownKind());
    }

    [TestMethod]
    public void ShownKind_SavedBeforeKindsAndNeitherDownloadedNorShipped_IsUnknown()
    {
        Assert.IsNull(new Product { CreatorKind = CreatorKind.File }.ShownKind());
    }
}
