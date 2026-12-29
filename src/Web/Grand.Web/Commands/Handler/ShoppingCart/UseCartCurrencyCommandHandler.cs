using Grand.Business.Core.Interfaces.Catalog.Prices;
using Grand.Business.Core.Interfaces.Customers;
using Grand.Domain.Customers;
using Grand.Domain.Directory;
using Grand.Mediator;
using Grand.Web.Commands.Models.ShoppingCart;

namespace Grand.Web.Commands.Handler.ShoppingCart;

public class UseCartCurrencyCommandHandler : IRequestHandler<UseCartCurrencyCommand, Currency?>
{
    private readonly ICustomerService _customerService;
    private readonly IProductCurrencyService _productCurrencyService;

    public UseCartCurrencyCommandHandler(IProductCurrencyService productCurrencyService,
        ICustomerService customerService)
    {
        _productCurrencyService = productCurrencyService;
        _customerService = customerService;
    }

    public async Task<Currency?> Handle(UseCartCurrencyCommand request, CancellationToken cancellationToken)
    {
        var cartCurrency = await _productCurrencyService.GetCartCurrency(request.Cart);
        if (cartCurrency == null || cartCurrency.Id == request.WorkingCurrency.Id) return null;

        await _customerService.UpdateUserField(request.Customer, SystemCustomerFieldNames.CurrencyId, cartCurrency.Id,
            request.Store.Id);
        return cartCurrency;
    }
}
