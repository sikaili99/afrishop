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
        ["Theme.Afrishop.Chip.Content"] = "Private access",
        ["Theme.Afrishop.Chip.File"] = "Downloads",
        ["Theme.Afrishop.Chip.Physical"] = "Physical goods",
        ["Theme.Afrishop.Creators.None"] = "No creators yet. Be the first to start selling.",
        ["Theme.Afrishop.Creators.Title"] = "Creators",
        ["Theme.Afrishop.Cta.Demo"] = "See live stores",
        ["Theme.Afrishop.Cta.Text"] = "Create a free account in a few minutes and put your first product up today.",
        ["Theme.Afrishop.Cta.Title"] = "Start selling on Afrishop",
        ["Theme.Afrishop.Dashboard"] = "Dashboard",
        ["Theme.Afrishop.Discover"] = "Discover",
        ["Theme.Afrishop.Footer.Legal"] = "Legal",
        ["Theme.Afrishop.Footer.SellToo"] = "Sell your own on",
        ["Theme.Afrishop.Footer.Support"] = "Support",
        ["Theme.Afrishop.Hero.Browse"] = "Discover products",
        ["Theme.Afrishop.Kind.Booking"] = "Booking",
        ["Theme.Afrishop.Kind.Content"] = "Access",
        ["Theme.Afrishop.Kind.Course"] = "Course",
        ["Theme.Afrishop.Kind.File"] = "Download",
        ["Theme.Afrishop.Kind.Membership"] = "Membership",
        ["Theme.Afrishop.Kind.Physical"] = "Physical",
        ["Theme.Afrishop.Kind.Ticket"] = "Event",
        ["Theme.Afrishop.Kinds.Booking"] = "Services and bookings",
        ["Theme.Afrishop.Kinds.Booking.Text"] = "Coaching calls, consultations and design work, paid before you start.",
        ["Theme.Afrishop.Kinds.Content"] = "Private links and access",
        ["Theme.Afrishop.Kinds.Content.Text"] = "Share a private video, a community invite or any link, shown only to people who paid.",
        ["Theme.Afrishop.Kinds.Course"] = "Courses and memberships",
        ["Theme.Afrishop.Kinds.Course.Text"] = "Video lessons your students work through, and members who pay you every month.",
        ["Theme.Afrishop.Kinds.File"] = "Downloads",
        ["Theme.Afrishop.Kinds.File.Text"] = "E-books, templates, presets, music and any other file. Buyers download it as soon as they pay.",
        ["Theme.Afrishop.Kinds.Physical"] = "Physical goods",
        ["Theme.Afrishop.Kinds.Physical.Text"] = "Books, clothing and crafts, delivered to your buyer's door.",
        ["Theme.Afrishop.Kinds.Soon"] = "Coming soon",
        ["Theme.Afrishop.Kinds.Ticket"] = "Event tickets",
        ["Theme.Afrishop.Kinds.Ticket.Text"] = "Tickets for workshops, classes, webinars and live events.",
        ["Theme.Afrishop.Kinds.Title"] = "Sell any kind of digital product",
        ["Theme.Afrishop.Landing.Eyebrow"] = "Built for African creators",
        ["Theme.Afrishop.Landing.Lead"] = "Your own store for e-books, templates, guides and private content. Buyers pay by mobile money or card and get it straight away.",
        ["Theme.Afrishop.Landing.Title"] = "The simple way to sell what you know",
        ["Theme.Afrishop.Nav.Currency"] = "Currency",
        ["Theme.Afrishop.Nav.Features"] = "Features",
        ["Theme.Afrishop.Nav.How"] = "How it works",
        ["Theme.Afrishop.Nav.Login"] = "Log in",
        ["Theme.Afrishop.Nav.Region"] = "Language and country",
        ["Theme.Afrishop.Nav.Register"] = "Register",
        ["Theme.Afrishop.Pay.Text"] = "Buyers in Zambia pay with MTN MoMo, Airtel Money or card. Buyers everywhere else pay by card. Prices show in your currency, with an estimate in theirs.",
        ["Theme.Afrishop.Pay.Title"] = "Get paid by buyers at home and abroad",
        ["Theme.Afrishop.Product.BookingInstant"] = "Your booking is confirmed as soon as you pay",
        ["Theme.Afrishop.Product.BuyNow"] = "Buy now",
        ["Theme.Afrishop.Product.DeliveryFee"] = "Delivery {0}",
        ["Theme.Afrishop.Product.CourseInstant"] = "Lessons open as soon as you pay",
        ["Theme.Afrishop.Product.Details"] = "Details",
        ["Theme.Afrishop.Product.EventOnline"] = "Online event",
        ["Theme.Afrishop.Product.InstantAccess"] = "Instant access after payment",
        ["Theme.Afrishop.Product.InstantDownload"] = "Instant download after payment",
        ["Theme.Afrishop.Product.MembershipCycle"] = "Every month, by card. Cancel any time from your account.",
        ["Theme.Afrishop.Product.MembershipInstant"] = "Member content opens as soon as you pay",
        ["Theme.Afrishop.Product.MoreFrom"] = "More from {0}",
        ["Theme.Afrishop.Product.PayWith"] = "Secure checkout",
        ["Theme.Afrishop.Product.SentToYou"] = "Sent to your address",
        ["Theme.Afrishop.Product.TicketInstant"] = "Your ticket is in your order as soon as you pay",
        ["Theme.Afrishop.Product.VisitStore"] = "Visit store",
        ["Theme.Afrishop.SearchPlaceholder"] = "Search e-books, courses, templates...",
        ["Theme.Afrishop.SeeAll"] = "See all",
        ["Theme.Afrishop.Setup.Card.Text"] = "Your e-book was paid with MTN MoMo.",
        ["Theme.Afrishop.Setup.Card.Title"] = "New sale",
        ["Theme.Afrishop.Setup.Cta"] = "Create your store",
        ["Theme.Afrishop.Setup.Paid"] = "Get paid",
        ["Theme.Afrishop.Setup.Paid.Text"] = "Buyers pay by mobile money or card and you see every sale.",
        ["Theme.Afrishop.Setup.Share"] = "Share your link",
        ["Theme.Afrishop.Setup.Share.Text"] = "Share your store link on WhatsApp, Instagram, TikTok or anywhere.",
        ["Theme.Afrishop.Setup.Title"] = "Set up in minutes",
        ["Theme.Afrishop.Setup.Upload"] = "Upload your product",
        ["Theme.Afrishop.Setup.Upload.Text"] = "Add an e-book, a template or a private link, and set your price.",
        ["Theme.Afrishop.Showcase.Count"] = "{0} creators already sell on Afrishop.",
        ["Theme.Afrishop.Showcase.CountOne"] = "1 creator already sells on Afrishop.",
        ["Theme.Afrishop.Showcase.Visit"] = "Visit store",
        ["Theme.Afrishop.StartSelling"] = "Start selling",
        ["Theme.Afrishop.Store.All"] = "All",
        ["Theme.Afrishop.Store.Empty"] = "This creator has no products yet.",
        ["Theme.Afrishop.Store.Featured"] = "Featured products",
        ["Theme.Afrishop.Store.Kinds"] = "Product types",
        ["Theme.Afrishop.Store.NoMatch"] = "No products match your search.",
        ["Theme.Afrishop.Store.Results"] = "{0} results",
        ["Theme.Afrishop.Store.Search"] = "Search this store",
        ["Theme.Afrishop.Store.ViewDetails"] = "View details",
        ["Theme.Afrishop.Tools.Dashboard"] = "Sales dashboard",
        ["Theme.Afrishop.Tools.Dashboard.Text"] = "See your orders and earnings by currency for any period.",
        ["Theme.Afrishop.Tools.Delivery"] = "Instant delivery",
        ["Theme.Afrishop.Tools.Delivery.Text"] = "Files and private links reach the buyer the moment payment clears.",
        ["Theme.Afrishop.Tools.Price"] = "Local prices",
        ["Theme.Afrishop.Tools.Price.Text"] = "Sell in kwacha or dollars, and buyers see an estimate in their own currency.",
        ["Theme.Afrishop.Tools.Store"] = "Your own store page",
        ["Theme.Afrishop.Tools.Store.Text"] = "One link with your photo, bio and every product, ready to share anywhere.",
        ["Theme.Afrishop.Tools.Title"] = "Everything you need to sell"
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
