using Afrishop.Payments.Gateways;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Afrishop.Payments.Tests.Gateways;

[TestClass]
public class PhoneNumbersTests
{
    [TestMethod]
    [DataRow("0971234567")]
    [DataRow("971234567")]
    [DataRow("+260 97 123 4567")]
    [DataRow("260971234567")]
    [DataRow("00260971234567")]
    public void Normalize_AnyWayABuyerTypesIt_GivesTheInternationalNumber(string input)
    {
        Assert.AreEqual("260971234567", PhoneNumbers.Normalize(input, "zm"));
    }

    [TestMethod]
    [DataRow("097123456")]
    [DataRow("09712345678")]
    [DataRow("2600971234567")]
    [DataRow("")]
    public void Normalize_ANumberThatCannotBeRight_IsRejected(string input)
    {
        Assert.IsNull(PhoneNumbers.Normalize(input, "zm"));
    }

    [TestMethod]
    public void Normalize_UnsupportedCountry_IsRejected()
    {
        Assert.IsNull(PhoneNumbers.Normalize("0971234567", "xx"));
    }

    [TestMethod]
    public void Mask_KeepsOnlyTheLastThreeDigits()
    {
        Assert.AreEqual("*********567", PhoneNumbers.Mask("260971234567"));
        Assert.AreEqual("**", PhoneNumbers.Mask("12"));
        Assert.AreEqual("", PhoneNumbers.Mask(null));
    }
}
