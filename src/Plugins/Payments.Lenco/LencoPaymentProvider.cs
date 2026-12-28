using Afrishop.Payments.Domain;
using Afrishop.Payments.Providers;
using Afrishop.Payments.Countries;
using Grand.Data;
using Grand.Infrastructure;
using Grand.Web.Common.Localization;

namespace Payments.Lenco;

/// <summary>
///     Lenco as a GrandNode payment method. Everything else comes from the shared gateway layer.
/// </summary>
public class LencoPaymentProvider : GatewayPaymentProviderBase
{
    private readonly LencoPaymentSettings _settings;
    private readonly IRequestTranslationService _translationService;

    public LencoPaymentProvider(
        LencoGateway gateway,
        IContextAccessor contextAccessor,
        IRepository<GatewayPaymentAttempt> attempts,
        LencoPaymentSettings settings,
        IRequestTranslationService translationService,
        IBuyerCountryService buyerCountry)
        : base(gateway, contextAccessor, attempts, buyerCountry)
    {
        _settings = settings;
        _translationService = translationService;
    }

    public override string ConfigurationUrl => LencoDefaults.ConfigurationUrl;
    public override string FriendlyName => _translationService.GetResource(LencoDefaults.FriendlyName);

    public override string GetFriendlyName(string languageId) =>
        _translationService.GetResource(LencoDefaults.FriendlyName, languageId, returnEmptyIfNotFound: true);

    public override int Priority => _settings.DisplayOrder;
    public override string LogoURL => "/Plugins/Payments.Lenco/logo.svg";

    public override Task<string> GetControllerRouteName() => Task.FromResult(LencoDefaults.PaymentInfoRoute);

    public override Task<string> Description() =>
        Task.FromResult(_translationService.GetResource(LencoDefaults.FriendlyName));
}
