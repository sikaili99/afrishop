using Grand.Web.Extensions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Grand.Web.Tests.Extensions;

[TestClass]
public class DeliveryContentExtensionsTests
{
    [TestMethod]
    public void ToDeliveryHtml_EncodesMarkup()
    {
        var html = "<script>alert(1)</script>".ToDeliveryHtml();

        Assert.AreEqual("&lt;script&gt;alert(1)&lt;/script&gt;", html);
    }

    [TestMethod]
    public void ToDeliveryHtml_LinksWebAddressesAndKeepsLineBreaks()
    {
        var html = "Join here: https://example.com/room?a=1&b=2.\nSee you".ToDeliveryHtml();

        Assert.AreEqual(
            "Join here: <a href=\"https://example.com/room?a=1&amp;b=2\" target=\"_blank\" rel=\"noopener noreferrer nofollow\">https://example.com/room?a=1&amp;b=2</a>.<br>See you",
            html);
    }

    [TestMethod]
    public void ToDeliveryHtml_AQuoteEndsTheAddress()
    {
        var html = "\"https://example.com\" onmouseover=x".ToDeliveryHtml();

        StringAssert.StartsWith(html, "&quot;<a href=\"https://example.com\" ");
        StringAssert.EndsWith(html, "</a>&quot; onmouseover=x");
    }

    [TestMethod]
    public void ToDeliveryHtml_OtherSchemesStayText()
    {
        Assert.AreEqual("javascript:alert(1)", "javascript:alert(1)".ToDeliveryHtml());
    }
}
