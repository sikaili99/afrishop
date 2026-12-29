using Grand.Web.Common.TagHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.FileProviders;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace Grand.Web.Common.Tests.TagHelpers;

[TestClass]
public class PluginFileVersionProviderTests
{
    private readonly Mock<IFileVersionProvider> _inner = new();
    private string _root = null!;

    [TestInitialize]
    public void Init()
    {
        _root = Directory.CreateTempSubdirectory().FullName;
        Directory.CreateDirectory(Path.Combine(_root, "Theme", "css"));
        File.WriteAllText(Path.Combine(_root, "Theme", "css", "site.css"), "body{}");
        _inner.Setup(x => x.AddFileVersionToPath(It.IsAny<PathString>(), It.IsAny<string>()))
            .Returns((PathString _, string path) => path + "?v=web");
    }

    [TestCleanup]
    public void Cleanup() => Directory.Delete(_root, true);

    private PluginFileVersionProvider Provider() => new(_inner.Object, new PhysicalFileProvider(_root));

    [TestMethod]
    public void PluginFile_GetsAStableContentHash()
    {
        using var provider = Provider();

        var first = provider.AddFileVersionToPath(PathString.Empty, "/Plugins/Theme/css/site.css");
        var second = provider.AddFileVersionToPath(PathString.Empty, "/Plugins/Theme/css/site.css");

        StringAssert.StartsWith(first, "/Plugins/Theme/css/site.css?v=");
        Assert.AreEqual(first, second);
        _inner.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void ChangedPluginFile_GetsANewHash()
    {
        using var before = Provider();
        var old = before.AddFileVersionToPath(PathString.Empty, "/Plugins/Theme/css/site.css");
        File.WriteAllText(Path.Combine(_root, "Theme", "css", "site.css"), "body{color:red}");
        using var after = Provider();

        Assert.AreNotEqual(old, after.AddFileVersionToPath(PathString.Empty, "/Plugins/Theme/css/site.css"));
    }

    [TestMethod]
    public void MissingPluginFile_IsLeftUnchanged()
    {
        using var provider = Provider();

        Assert.AreEqual("/Plugins/Theme/css/none.css",
            provider.AddFileVersionToPath(PathString.Empty, "/Plugins/Theme/css/none.css"));
    }

    [TestMethod]
    public void WebRootFile_GoesToTheFrameworkProvider()
    {
        using var provider = Provider();

        Assert.AreEqual("/theme/css/common.css?v=web",
            provider.AddFileVersionToPath(PathString.Empty, "/theme/css/common.css"));
    }
}
