using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Afrishop.Payments.Gateways;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Payments.Lenco;

namespace Afrishop.Payments.Tests.Lenco;

[TestClass]
public class LencoGatewayTests
{
    private static string Sign(string secretKey, byte[] body)
    {
        var key = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secretKey)));
        return Convert.ToHexStringLower(HMACSHA512.HashData(Encoding.UTF8.GetBytes(key), body));
    }

    [TestMethod]
    public void SignatureIsValid_SignedWithTheSecretKey_IsAccepted()
    {
        var body = Encoding.UTF8.GetBytes("""{"event":"collection.successful"}""");

        Assert.IsTrue(LencoGateway.SignatureIsValid("sk_test", body, Sign("sk_test", body)));
    }

    [TestMethod]
    public void SignatureIsValid_OtherKeyChangedBodyOrNotHex_IsRejected()
    {
        var body = Encoding.UTF8.GetBytes("""{"event":"collection.successful"}""");
        var signature = Sign("sk_test", body);

        Assert.IsFalse(LencoGateway.SignatureIsValid("sk_other", body, signature));
        Assert.IsFalse(LencoGateway.SignatureIsValid("sk_test", Encoding.UTF8.GetBytes("{}"), signature));
        Assert.IsFalse(LencoGateway.SignatureIsValid("sk_test", body, "not-hex"));
    }

    [TestMethod]
    [DataRow("successful", GatewayPaymentStatus.Successful)]
    [DataRow(" Settled ", GatewayPaymentStatus.Successful)]
    [DataRow("declined", GatewayPaymentStatus.Failed)]
    [DataRow("otp-required", GatewayPaymentStatus.OtpRequired)]
    [DataRow("pay-offline", GatewayPaymentStatus.Pending)]
    [DataRow(null, GatewayPaymentStatus.Pending)]
    public void MapStatus_TranslatesLencoStatuses(string? status, GatewayPaymentStatus expected)
    {
        Assert.AreEqual(expected, LencoGateway.MapStatus(status));
    }

    [TestMethod]
    public void SafeReason_NeverPassesOnTheProvidersMessage()
    {
        Assert.AreEqual("There is not enough money in the mobile money account.",
            LencoGateway.SafeReason("Insufficient funds"));
        Assert.IsNull(LencoGateway.SafeReason("Transfer to JOHN BANDA could not be processed"));
    }

    [TestMethod]
    public void Num_ReadsNumbersAndNumericStrings()
    {
        var json = JsonDocument.Parse("""{"a":350,"b":"350.50","c":"x"}""").RootElement;

        Assert.AreEqual(350, LencoGateway.Num(json, "a"));
        Assert.AreEqual(350.5, LencoGateway.Num(json, "b"));
        Assert.IsNull(LencoGateway.Num(json, "c"));
        Assert.IsNull(LencoGateway.Num(json, "missing"));
    }
}
