using System.Net.Mail;
using Afrishop.Payments.Gateways;
using Afrishop.Payments.Infrastructure;
using Afrishop.Payments.Services;
using Grand.Business.Core.Commands.Checkout.Orders;
using Grand.Business.Core.Enums.Checkout;
using Grand.Business.Core.Interfaces.Checkout.Payments;
using Grand.Infrastructure;
using Grand.Web.Extensions;
using Grand.Web.Common.Extensions;
using Grand.Business.Core.Extensions;
using Grand.Domain.Common;
using Grand.Domain.Customers;
using Grand.Domain.Directory;
using Grand.Domain.Orders;
using Grand.Domain.Payments;
using Grand.Domain.Shipping;
using Grand.Domain.Stores;
using Grand.Web.Features.Models.Checkout;
using Grand.Web.Features.Models.ShoppingCart;
using Grand.Web.Models.Checkout;
using Microsoft.AspNetCore.Mvc;

namespace Grand.Web.Controllers;

/// <summary>
///     The checkout on one page: the buyer's details, a delivery address when something ships, how to pay, and one
///     button that places the order and starts the payment
/// </summary>
public partial class CheckoutController
{
    private IGatewayPaymentService? Gateways => HttpContext.RequestServices.GetService<IGatewayPaymentService>();

    private async Task<OnePageCheckoutModel> PrepareOnePage(IList<ShoppingCartItem> cart)
    {
        var customer = _contextAccessor.WorkContext.CurrentCustomer;
        var store = _contextAccessor.StoreContext.CurrentStore;
        var currency = _contextAccessor.WorkContext.WorkingCurrency;
        var language = _contextAccessor.WorkContext.WorkingLanguage;
        var country = await _buyerCountryService.GetCountry(customer);

        var model = new OnePageCheckoutModel {
            ShippingRequired = cart.RequiresShipping(),
            CurrencyCode = currency.CurrencyCode,
            Form = Prefill(customer, country?.Id)
        };

        if (model.ShippingRequired)
        {
            await SelectCheapestShipping(cart, new Address { CountryId = model.Form.CountryId });
            var billing = await _mediator.Send(new GetBillingAddress {
                Cart = cart,
                Currency = currency,
                Customer = customer,
                Language = language,
                Store = store,
                SelectedCountryId = model.Form.CountryId
            });
            model.Countries = billing.BillingNewAddress.AvailableCountries;
        }

        model.PaymentRequired = await _mediator.Send(new GetIsPaymentWorkflowRequired { Cart = cart, UseLoyaltyPoints = false });
        if (model.PaymentRequired)
        {
            model.PaymentOptions = await PaymentOptions(cart, currency, country);
            model.IsSubscription = await _recurringPaymentService.HasRecurringProducts(cart);
            if (!model.IsSubscription && model.PaymentOptions.All(o => o.Channel != PaymentChannel.MobileMoney) &&
                await MobileMoneyCurrency(currency, country) is { } local)
            {
                model.MobileMoneyCurrencyCode = local.CurrencyCode;
                model.MobileMoneyCurrencyUrl = Url.RouteUrl("ChangeCurrency",
                    new { currencyCode = local.CurrencyCode, returnUrl = Url.RouteUrl("Checkout") });
            }
        }

        var cartModel = await _mediator.Send(new GetShoppingCart {
            Cart = cart,
            IsEditable = false,
            Customer = customer,
            Currency = currency,
            Language = language,
            TaxDisplayType = _contextAccessor.WorkContext.TaxDisplayType,
            Store = store,
            Host = _contextAccessor.StoreContext.CurrentHost
        });
        model.Items = cartModel.Items;
        model.Totals = await _mediator.Send(new GetOrderTotals {
            Cart = cart,
            IsEditable = false,
            Customer = customer,
            Currency = currency,
            Language = language,
            TaxDisplayType = _contextAccessor.WorkContext.TaxDisplayType,
            Store = store
        });
        return model;
    }

    private static OnePageCheckoutForm Prefill(Customer customer, string? countryId)
    {
        var address = customer.BillingAddress ?? customer.Addresses.FirstOrDefault();
        return new OnePageCheckoutForm {
            FullName = $"{address?.FirstName} {address?.LastName}".Trim(),
            Email = string.IsNullOrEmpty(customer.Email) ? address?.Email : customer.Email,
            Phone = address?.PhoneNumber,
            Address1 = address?.Address1,
            City = address?.City,
            CountryId = string.IsNullOrEmpty(address?.CountryId) ? countryId : address.CountryId
        };
    }

    /// <summary>
    ///     The ways to pay in the buyer's currency: each payment method, with a gateway split into its channels
    /// </summary>
    private async Task<IList<OnePagePaymentOption>> PaymentOptions(IList<ShoppingCartItem> cart, Currency currency,
        Country? country)
    {
        var methods = await _mediator.Send(new GetPaymentMethod {
            Cart = cart,
            Currency = currency,
            Customer = _contextAccessor.WorkContext.CurrentCustomer,
            FilterByCountryId = country?.Id ?? "",
            Language = _contextAccessor.WorkContext.WorkingLanguage,
            Store = _contextAccessor.StoreContext.CurrentStore,
            TaxDisplayType = _contextAccessor.WorkContext.TaxDisplayType
        }, HttpContext.RequestAborted);

        var options = new List<OnePagePaymentOption>();
        foreach (var method in methods.PaymentMethods)
        {
            if (method.PaymentMethodSystemName is not { } systemName ||
                await GetPaymentMethodRefusal(cart, systemName) != null) continue;
            if (Gateways?.FindGateway(systemName) is not { } gateway)
            {
                options.Add(new OnePagePaymentOption(systemName, systemName, method.Name ?? systemName));
                continue;
            }

            foreach (var channel in await gateway.GetChannels(_contextAccessor.StoreContext.CurrentStore.Id,
                         currency.CurrencyCode, country?.TwoLetterIsoCode?.ToLowerInvariant()))
                options.Add(new OnePagePaymentOption($"{systemName}|{(int)channel.Channel}", systemName, channel.Label,
                    channel.Channel, channel.Operators));
        }

        return options;
    }

    /// <summary>
    ///     The buyer's local currency, when a gateway takes mobile money in it and they are paying in another
    /// </summary>
    private async Task<Currency?> MobileMoneyCurrency(Currency currency, Country? country)
    {
        var customer = _contextAccessor.WorkContext.CurrentCustomer;
        var storeId = _contextAccessor.StoreContext.CurrentStore.Id;
        if (Gateways is not { } gateways ||
            await _buyerCountryService.GetLocalCurrency(customer) is not { } local ||
            local.Id == currency.Id) return null;

        foreach (var method in await _paymentService.LoadActivePaymentMethods(customer, storeId))
            if (gateways.FindGateway(method.SystemName) is { } gateway &&
                (await gateway.GetChannels(storeId, local.CurrencyCode, country?.TwoLetterIsoCode?.ToLowerInvariant()))
                .Any(c => c.Channel == PaymentChannel.MobileMoney))
                return local;
        return null;
    }

    private async Task<ShippingOption?> SelectCheapestShipping(IList<ShoppingCartItem> cart, Address address)
    {
        var customer = _contextAccessor.WorkContext.CurrentCustomer;
        var store = _contextAccessor.StoreContext.CurrentStore;
        var options = (await _shippingService.GetShippingOptions(customer, cart, address, "", store)).ShippingOptions
            .ToList();
        var cheapest = options.OrderBy(o => o.Rate).FirstOrDefault();
        await _customerService.UpdateUserField(customer, SystemCustomerFieldNames.OfferedShippingOptions, options,
            store.Id);
        await _customerService.UpdateUserField(customer, SystemCustomerFieldNames.SelectedShippingOption, cheapest,
            store.Id);
        return cheapest;
    }

    [HttpPost]
    public virtual async Task<IActionResult> PlaceOrder(OnePageCheckoutForm form)
    {
        try
        {
            var customer = _contextAccessor.WorkContext.CurrentCustomer;
            var store = _contextAccessor.StoreContext.CurrentStore;
            var cart = await _shoppingCartService.GetCurrentCart(_contextAccessor,
                ShoppingCartType.ShoppingCart, ShoppingCartType.Auctions);
            if (!cart.Any())
                return Json(new { redirect = Url.RouteUrl("ShoppingCart") });
            if (await _groupService.IsGuest(customer) && !await GuestCanCheckOut(cart))
                return Json(new { redirect = Url.RouteUrl("Login", new { returnUrl = Url.RouteUrl("Checkout") }) });

            var shipping = cart.RequiresShipping();
            var paymentRequired = await _mediator.Send(new GetIsPaymentWorkflowRequired { Cart = cart, UseLoyaltyPoints = false });
            var country = await _buyerCountryService.GetCountry(customer);
            OnePagePaymentOption? option = null;
            var errors = new Dictionary<string, string>();

            if (string.IsNullOrWhiteSpace(form.FullName))
                errors[nameof(form.FullName)] = _translationService.GetResource("Checkout.OnePage.NameRequired");
            if (string.IsNullOrWhiteSpace(form.Email) || !MailAddress.TryCreate(form.Email.Trim(), out _))
                errors[nameof(form.Email)] = _translationService.GetResource("Checkout.OnePage.EmailInvalid");
            if (string.IsNullOrWhiteSpace(form.Phone))
                errors[nameof(form.Phone)] = _translationService.GetResource("Checkout.OnePage.PhoneRequired");
            if (shipping && (string.IsNullOrWhiteSpace(form.Address1) || string.IsNullOrWhiteSpace(form.City) ||
                             string.IsNullOrEmpty(form.CountryId)))
                errors[nameof(form.Address1)] = _translationService.GetResource("Checkout.OnePage.AddressRequired");
            if (paymentRequired)
            {
                option = (await PaymentOptions(cart, _contextAccessor.WorkContext.WorkingCurrency, country))
                    .FirstOrDefault(o => o.Key == form.Option);
                if (option == null)
                    errors[nameof(form.Option)] = _translationService.GetResource("Checkout.OnePage.ChoosePayment");
                else if (option.Operators is { Count: > 0 } operators && operators.All(o => o.Code != form.Operator))
                    errors[nameof(form.Operator)] = _translationService.GetResource("Checkout.OnePage.ChooseNetwork");
            }

            if (errors.Count > 0)
                return Json(new { errors });

            var address = await SaveBuyerAddress(form, shipping ? form.CountryId : country?.Id, shipping);
            if (shipping)
            {
                customer.ShippingAddress = address;
                await _customerService.UpdateShippingAddress(address, customer.Id);
                if (await SelectCheapestShipping(cart, address) == null)
                    return Json(new {
                        errors = new Dictionary<string, string> {
                            [nameof(form.Address1)] = _translationService.GetResource("Checkout.OnePage.NoDelivery")
                        }
                    });
            }
            else
            {
                await _customerService.UpdateUserField<ShippingOption>(customer,
                    SystemCustomerFieldNames.SelectedShippingOption, null, store.Id);
            }

            IPaymentProvider? paymentMethod = null;
            if (option != null)
            {
                paymentMethod = _paymentService.LoadPaymentMethodBySystemName(option.PaymentMethod)
                                ?? throw new Exception("Selected payment method can't be loaded");
                await _customerService.UpdateUserField(customer, SystemCustomerFieldNames.SelectedPaymentMethod,
                    option.PaymentMethod, store.Id);
                var initial = await paymentMethod.InitPaymentTransaction();
                await _customerService.UpdateUserField(customer, SystemCustomerFieldNames.PaymentTransaction,
                    initial?.Id, store.Id);
            }

            if (!await _mediator.Send(new GetMinOrderPlaceIntervalValid { Customer = customer, Store = store }))
                return Json(new { error = _translationService.GetResource("Checkout.MinOrderPlacementInterval") });

            var result = await _mediator.Send(new PlaceOrderCommand {
                Context = _contextAccessor.CalculationContext(),
                Language = _contextAccessor.WorkContext.WorkingLanguage,
                Host = store.LinkHost(_contextAccessor.StoreContext.CurrentHost),
                OriginalCustomerIfImpersonated = _contextAccessor.WorkContext.OriginalCustomerIfImpersonated
            });
            if (!result.Success)
                return Json(new { error = string.Join(" ", result.Errors) });

            var transaction = result.PaymentTransaction;
            var completed = Url.RouteUrl("CheckoutCompleted", new { orderId = result.PlacedOrder?.Id });
            if (paymentMethod == null || transaction == null)
                return Json(new { redirect = completed });

            if (option?.Channel is { } channel && Gateways?.FindGateway(option.PaymentMethod) is { } gateway)
                return Json(new {
                    pay = new {
                        url = Url.RouteUrl(PaymentRoutes.Pay,
                            new { gateway = gateway.SystemName, orderGuid = transaction.OrderGuid }),
                        channel = (int)channel,
                        @operator = form.Operator,
                        phone = form.Phone?.Trim()
                    }
                });

            if (paymentMethod.PaymentMethodType == PaymentMethodType.Redirection)
                return Json(new {
                    redirect = Url.Action("CompleteRedirectionPayment", "Checkout",
                        new { paymentTransactionId = transaction.Id })
                });

            await _paymentService.PostProcessPayment(transaction);
            return Json(new { redirect = completed });
        }
        catch (Exception exc)
        {
            _logger.LogWarning(exc, "One page checkout failed");
            return Json(new { error = exc.Message });
        }
    }

    /// <summary>
    ///     The buyer's details as their billing address, reusing one they already have with the same values
    /// </summary>
    private async Task<Address> SaveBuyerAddress(OnePageCheckoutForm form, string? countryId, bool withStreet)
    {
        var customer = _contextAccessor.WorkContext.CurrentCustomer;
        var name = form.FullName!.Trim();
        var space = name.IndexOf(' ');
        var firstName = space < 0 ? name : name[..space];
        var lastName = space < 0 ? "" : name[(space + 1)..].Trim();
        var email = form.Email!.Trim();
        var phone = form.Phone!.Trim();
        var street = withStreet ? form.Address1?.Trim() : null;
        var city = withStreet ? form.City?.Trim() : null;

        var address = customer.Addresses.FindAddress(firstName, lastName, phone, email, null, null, street, null, city,
            null, null, countryId);
        if (address == null)
        {
            address = new Address {
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                PhoneNumber = phone,
                Address1 = street,
                City = city,
                CountryId = countryId,
                AddressType = AddressType.Any
            };
            customer.Addresses.Add(address);
            await _customerService.InsertAddress(address, customer.Id);
        }

        customer.BillingAddress = address;
        await _customerService.UpdateBillingAddress(address, customer.Id);
        return address;
    }
}
