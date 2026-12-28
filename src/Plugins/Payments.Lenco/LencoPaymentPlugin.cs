using Afrishop.Payments.Tasks;
using Grand.Business.Core.Interfaces.Common.Configuration;
using Grand.Business.Core.Interfaces.Common.Directory;
using Grand.Business.Core.Interfaces.Common.Localization;
using Grand.Data;
using Grand.Domain.Payments;
using Grand.Domain.Tasks;
using Grand.Infrastructure.Plugins;

namespace Payments.Lenco;

public class LencoPaymentPlugin(
    ISettingService settingService,
    IPluginTranslateResource pluginTranslateResource,
    IRepository<ScheduleTask> scheduleTasks,
    ICountryService countryService)
    : BasePlugin, IPlugin
{
    private static readonly Dictionary<string, string> Resources = new() {
        [LencoDefaults.FriendlyName] = "Mobile money or card (Lenco)",
        ["Plugins.Payments.Lenco.Fields.Environment"] = "Environment",
        ["Plugins.Payments.Lenco.Fields.SecretKey"] = "API secret key",
        ["Plugins.Payments.Lenco.Fields.PublicKey"] = "Public key (card checkout)",
        ["Plugins.Payments.Lenco.Fields.Country"] = "Mobile money country",
        ["Plugins.Payments.Lenco.Fields.EnableMobileMoney"] = "Accept mobile money",
        ["Plugins.Payments.Lenco.Fields.EnableCard"] = "Accept cards",
        ["Plugins.Payments.Lenco.Fields.FeeBearer"] = "Mobile money fee paid by",
        ["Plugins.Payments.Lenco.Fields.Description"] = "Note shown at checkout",
        ["Plugins.Payments.Lenco.Fields.DisplayOrder"] = "Display order"
    };

    /// <summary>
    ///     Card payments for buyers outside Lenco's countries go through Stripe.
    /// </summary>
    private const string CardFallbackProvider = "Payments.StripeCheckout";

    public override string ConfigurationUrl() => LencoDefaults.ConfigurationUrl;

    public override async Task Install()
    {
        await settingService.SaveSetting(new LencoPaymentSettings {
            Environment = "sandbox",
            Country = "zm",
            EnableMobileMoney = true,
            EnableCard = true,
            FeeBearer = "merchant",
            Description = "Pay with Airtel Money, MTN Mobile Money or your card. After placing the order you will " +
                          "approve the payment on your phone or in a secure card window.",
            DisplayOrder = 0
        });

        foreach (var (key, value) in Resources)
            await pluginTranslateResource.AddOrUpdatePluginTranslateResource(key, value);

        await GatewayPaymentReconcileTask.EnsureScheduled(scheduleTasks);

        await HideCardFallbackInLencoCountries();

        await base.Install();
    }

    public override async Task Uninstall()
    {
        await settingService.DeleteSetting<LencoPaymentSettings>();
        foreach (var key in Resources.Keys)
            await pluginTranslateResource.DeletePluginTranslationResource(key);

        //the reconciliation task is shared by every gateway plugin and is left in place
        await base.Uninstall();
    }

    /// <summary>
    ///     Buyers in a Lenco country pay with Lenco (mobile money or card), so Stripe is restricted there. Uses
    ///     GrandNode's payment restrictions (Admin > Configuration > Payments > Restrictions), where it can be changed;
    ///     existing restrictions are kept.
    /// </summary>
    private async Task HideCardFallbackInLencoCountries()
    {
        var key = $"PaymentMethodRestictions.{CardFallbackProvider}";
        var restricted = await settingService.GetSettingByKey<PaymentRestrictedSettings>(key) ??
                         new PaymentRestrictedSettings();
        var changed = false;
        foreach (var isoCode in LencoDefaults.Countries.Keys)
        {
            var country = await countryService.GetCountryByTwoLetterIsoCode(isoCode.ToUpperInvariant());
            if (country == null || restricted.Ids.Contains(country.Id)) continue;
            restricted.Ids.Add(country.Id);
            changed = true;
        }

        if (changed)
            await settingService.SetSetting(key, restricted);
    }
}
