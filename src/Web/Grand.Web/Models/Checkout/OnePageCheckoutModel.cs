using Afrishop.Payments.Gateways;
using Grand.Web.Models.ShoppingCart;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Grand.Web.Models.Checkout;

/// <summary>
///     Everything the buyer sees and fills in on the one checkout page
/// </summary>
public class OnePageCheckoutModel
{
    public OnePageCheckoutForm Form { get; set; } = new();
    public bool ShippingRequired { get; set; }
    public bool PaymentRequired { get; set; }
    public IList<SelectListItem> Countries { get; set; } = new List<SelectListItem>();
    public IList<OnePagePaymentOption> PaymentOptions { get; set; } = new List<OnePagePaymentOption>();

    /// <summary>
    ///     Set when the cart holds a membership: it is billed every cycle, so only a method that charges cycles pays it
    /// </summary>
    public bool IsSubscription { get; set; }

    /// <summary>
    ///     Set when mobile money is not taken in the buyer's currency but is in their country's: offered as a switch
    /// </summary>
    public string? MobileMoneyCurrencyCode { get; set; }

    public string? MobileMoneyCurrencyUrl { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public IList<ShoppingCartModel.ShoppingCartItemModel> Items { get; set; } = new List<ShoppingCartModel.ShoppingCartItemModel>();
    public OrderTotalsModel Totals { get; set; } = new();
}

/// <summary>
///     A way to pay: a payment method, or one channel of a payment gateway such as mobile money or card
/// </summary>
/// <param name="Key">Posted back as <see cref="OnePageCheckoutForm.Option" /></param>
public sealed record OnePagePaymentOption(
    string Key,
    string PaymentMethod,
    string Label,
    PaymentChannel? Channel = null,
    IReadOnlyList<MobileMoneyOperator>? Operators = null);

/// <summary>
///     What the buyer posts
/// </summary>
public class OnePageCheckoutForm
{
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address1 { get; set; }
    public string? City { get; set; }
    public string? CountryId { get; set; }
    public string? Option { get; set; }
    public string? Operator { get; set; }
}
