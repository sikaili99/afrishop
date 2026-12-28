using FluentValidation;
using Grand.Business.Core.Interfaces.Catalog.Prices;
using Grand.Business.Core.Interfaces.Catalog.Products;
using Grand.Business.Core.Interfaces.Common.Directory;
using Grand.Business.Core.Interfaces.Common.Localization;
using Grand.Domain.Catalog;
using Grand.Domain.Customers;
using Grand.Domain.Localization;
using Grand.Domain.Orders;
using Grand.Domain.Stores;

namespace Grand.Business.Checkout.Validators;

public record ShoppingCartWarningsValidatorRecord(
    Customer Customer,
    Store Store,
    IList<ShoppingCartItem> ShoppingCarts,
    Language Language);

public class ShoppingCartWarningsValidator : AbstractValidator<ShoppingCartWarningsValidatorRecord>
{
    public ShoppingCartWarningsValidator(ITranslationService translationService, IProductService productService,
        IGroupService groupService, IProductCurrencyService? productCurrencyService = null)
    {
        RuleFor(x => x).CustomAsync(async (value, context, _) =>
        {
            var hasStandardProducts = false;
            var hasRecurringProducts = false;
            var hasRecurringProductsMix = false;
            var currencies = new HashSet<string>();

            (RecurringCyclePeriod recurringCyclePeriod, int recurringCycleLength, int recurringTotalCycles)?
                recurringProducts = null;

            foreach (var sci in value.ShoppingCarts)
            {
                var product = await productService.GetProductById(sci.ProductId);
                if (product == null)
                {
                    context.AddFailure(string.Format(translationService.GetResource("ShoppingCart.CannotLoadProduct", value.Language.Id),
                        sci.ProductId));
                    return;
                }

                if (productCurrencyService != null && sci.ShoppingCartTypeId != ShoppingCartType.Wishlist)
                    currencies.Add((await productCurrencyService.GetProductCurrency(product)).CurrencyCode);

                if (product.IsRecurring)
                {
                    hasRecurringProducts = true;
                    if (!recurringProducts.HasValue)
                        recurringProducts = (product.RecurringCyclePeriodId, product.RecurringCycleLength,
                            product.RecurringTotalCycles);
                    else if (recurringProducts.Value.recurringCyclePeriod != product.RecurringCyclePeriodId ||
                             recurringProducts.Value.recurringCycleLength != product.RecurringCycleLength ||
                             recurringProducts.Value.recurringTotalCycles != product.RecurringTotalCycles
                            )
                        hasRecurringProductsMix = true;
                }
                else
                {
                    hasStandardProducts = true;
                }
            }

            //products are paid in the currency their sellers set, so one checkout holds one currency
            if (currencies.Count > 1)
                context.AddFailure(translationService.GetResource("ShoppingCart.CannotMixCurrencies", value.Language.Id));

            //don't mix standard and recurring products
            if (hasStandardProducts && hasRecurringProducts)
                context.AddFailure(translationService.GetResource("ShoppingCart.CannotMixStandardAndAutoshipProducts", value.Language.Id));

            //don't mix recurring products
            if (hasRecurringProducts && hasRecurringProductsMix)
                context.AddFailure(translationService.GetResource("ShoppingCart.CannotMixRecurringProducts", value.Language.Id));

            //a recurring payment is cancelled from My account, so a guest has to log in or register first; a wishlist
            //buys nothing
            if (hasRecurringProducts && value.ShoppingCarts.Any(x => x.ShoppingCartTypeId != ShoppingCartType.Wishlist) &&
                await groupService.IsGuest(value.Customer))
                context.AddFailure(translationService.GetResource("ShoppingCart.RecurringProductsRequireAccount", value.Language.Id));
        });
    }
}