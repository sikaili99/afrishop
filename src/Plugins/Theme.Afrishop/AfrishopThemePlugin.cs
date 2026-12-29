using Grand.Business.Core.Interfaces.Common.Localization;
using Grand.Infrastructure.Plugins;

namespace Theme.Afrishop;

/// <summary>
///     Plugin
/// </summary>
public class AfrishopThemePlugin(IPluginTranslateResource pluginTranslateResource) : BasePlugin, IPlugin
{
    //storefront labels the Afrishop views render that Grand.Web has no resource for
    public static readonly IReadOnlyDictionary<string, string> Resources = new Dictionary<string, string> {
        ["Theme.Afrishop.Badge.Auction"] = "Auction",
        ["Theme.Afrishop.Badge.Bundle"] = "Bundle",
        ["Theme.Afrishop.Badge.New"] = "New",
        ["Theme.Afrishop.Badge.Sale"] = "Sale",
        ["Theme.Afrishop.Band.Text"] = "Set up your page in minutes. Buyers pay by mobile money or card and download straight away.",
        ["Theme.Afrishop.Band.Title"] = "Your knowledge is worth paying for",
        ["Theme.Afrishop.Categories.Title"] = "Browse by category",
        ["Theme.Afrishop.Creator.Count"] = "{0} products",
        ["Theme.Afrishop.Creator.CountOne"] = "1 product",
        ["Theme.Afrishop.Creator.Products"] = "Products by {0}",
        ["Theme.Afrishop.Creators.None"] = "No creators yet. Be the first to start selling.",
        ["Theme.Afrishop.Creators.Title"] = "Creators",
        ["Theme.Afrishop.Dashboard"] = "Dashboard",
        ["Theme.Afrishop.Discover"] = "Discover",
        ["Theme.Afrishop.Footer.SellToo"] = "Sell your own on",
        ["Theme.Afrishop.Hero.Browse"] = "Discover products",
        ["Theme.Afrishop.Hero.Lead"] = "Sell e-books, courses, templates and more. Get paid by mobile money or card, and your buyers download instantly.",
        ["Theme.Afrishop.Hero.Title"] = "Turn what you know into income",
        ["Theme.Afrishop.Kind.Content"] = "Access",
        ["Theme.Afrishop.Kind.File"] = "Download",
        ["Theme.Afrishop.Product.BuyNow"] = "Buy now",
        ["Theme.Afrishop.Product.InstantDownload"] = "Instant download after payment",
        ["Theme.Afrishop.Product.InstantAccess"] = "Instant access after payment",
        ["Theme.Afrishop.Product.PayWith"] = "Secure checkout",
        ["Theme.Afrishop.SearchPlaceholder"] = "Search e-books, courses, templates...",
        ["Theme.Afrishop.SeeAll"] = "See all",
        ["Theme.Afrishop.StartSelling"] = "Start selling",
        ["Theme.Afrishop.Step.Upload"] = "Upload your product",
        ["Theme.Afrishop.Step.Upload.Text"] = "A PDF, a course, a template or any file.",
        ["Theme.Afrishop.Step.Share"] = "Share your link",
        ["Theme.Afrishop.Step.Share.Text"] = "Your own creator page and product links.",
        ["Theme.Afrishop.Step.Paid"] = "Get paid",
        ["Theme.Afrishop.Step.Paid.Text"] = "Mobile money or card."
    };

    public override async Task Install()
    {
        foreach (var (name, value) in Resources)
            await pluginTranslateResource.AddOrUpdatePluginTranslateResource(name, value);

        await base.Install();
    }

    public override async Task Uninstall()
    {
        foreach (var name in Resources.Keys)
            await pluginTranslateResource.DeletePluginTranslationResource(name);

        await base.Uninstall();
    }
}
