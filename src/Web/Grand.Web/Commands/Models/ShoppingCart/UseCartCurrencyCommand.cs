using Grand.Domain.Customers;
using Grand.Domain.Directory;
using Grand.Domain.Orders;
using Grand.Mediator;

namespace Grand.Web.Commands.Models.ShoppingCart;

/// <summary>
///     Makes the customer's currency the one the cart's products are sold in, so the cart is paid in the sellers'
///     currency. Returns the new currency when it changed: the current request still works in the old one
/// </summary>
public class UseCartCurrencyCommand : IRequest<Currency?>
{
    public required Customer Customer { get; set; }
    public required Domain.Stores.Store Store { get; set; }
    public required Currency WorkingCurrency { get; set; }
    public required IList<ShoppingCartItem> Cart { get; set; }
}
