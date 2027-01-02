using System.Collections.Frozen;

namespace Grand.Domain.Catalog;

/// <summary>
///     What a creator sells with the product, picked when they add it. It decides what the seller form shows and what
///     the buyer gets once they have paid.
/// </summary>
public enum CreatorKind
{
    File = 0,
    Content = 10,
    Physical = 20,
    Course = 30,
    Ticket = 40,
    Booking = 50,
    Membership = 60
}

/// <summary>
///     What a kind of product needs and gives: the seller form shows the sections it needs and the buyer gets what it
///     delivers. A kind not yet available cannot be picked.
/// </summary>
public sealed record CreatorKindProfile(
    CreatorKind Kind,
    bool IsAvailable,
    bool DeliversFile = false,
    bool DeliversContent = false,
    bool IsShipped = false,
    bool IsEvent = false,
    bool IsBooking = false,
    bool HasLessons = false,
    bool IsMembership = false);

public static class CreatorKindExtensions
{
    private static readonly IReadOnlyDictionary<CreatorKind, CreatorKindProfile> Profiles =
        new CreatorKindProfile[] {
            new(CreatorKind.File, IsAvailable: true, DeliversFile: true),
            new(CreatorKind.Content, IsAvailable: true, DeliversContent: true),
            new(CreatorKind.Physical, IsAvailable: true, IsShipped: true),
            new(CreatorKind.Course, IsAvailable: true, HasLessons: true),
            new(CreatorKind.Ticket, IsAvailable: true, IsEvent: true),
            new(CreatorKind.Booking, IsAvailable: true, IsBooking: true),
            new(CreatorKind.Membership, IsAvailable: true, DeliversContent: true, IsMembership: true)
        }.ToFrozenDictionary(x => x.Kind);

    /// <summary>
    ///     The kinds a creator can pick when adding a product
    /// </summary>
    public static IReadOnlyList<CreatorKind> Available { get; } =
        Profiles.Values.Where(x => x.IsAvailable).Select(x => x.Kind).Order().ToArray();

    public static CreatorKindProfile Profile(this CreatorKind kind) =>
        Profiles.TryGetValue(kind, out var profile) ? profile : new CreatorKindProfile(kind, IsAvailable: false);

    public static bool IsAvailable(this CreatorKind kind) => kind.Profile().IsAvailable;

    /// <summary>
    ///     Sets what follows from the product's kind: a file is downloaded, only physical goods are shipped, a booking
    ///     is sold by the slots of its calendar, and an event's tickets are limited to its seats and stop selling when it
    ///     starts. A membership is billed every month until the buyer cancels it.
    /// </summary>
    public static void ApplyCreatorKind(this Product product)
    {
        var profile = product.CreatorKind.Profile();
        product.IsDownload = profile.DeliversFile;
        product.IsShipEnabled = profile.IsShipped;
        product.IsRecurring = profile.IsMembership;
        if (profile.IsMembership)
        {
            product.RecurringCycleLength = 1;
            product.RecurringCyclePeriodId = RecurringCyclePeriod.Months;
            product.RecurringTotalCycles = 0;
        }
        if (profile.IsBooking)
        {
            product.ProductTypeId = ProductType.Reservation;
            if (product.Interval < 1) product.Interval = 1;
        }

        if (!profile.IsEvent) return;

        product.ManageInventoryMethodId = ManageInventoryMethod.ManageStock;
        product.BackorderModeId = BackorderMode.NoBackorders;
        product.AllowOutOfStockSubscriptions = false;
        product.AvailableEndDateTimeUtc = product.EventStartsOnUtc;
        if (product.EventIsOnline) product.EventVenue = null;
    }

    /// <summary>
    ///     The kind a buyer is shown, or null when it cannot be told. A product saved before kinds existed loads as a
    ///     file; a file a creator adds is always a download, so one that is not was saved before. It is physical goods
    ///     when it ships or groups other products, which ship themselves
    /// </summary>
    public static CreatorKind? ShownKind(this Product product)
    {
        if (product.CreatorKind != CreatorKind.File || product.IsDownload) return product.CreatorKind;
        return product.IsShipEnabled || product.ProductTypeId == ProductType.GroupedProduct
            ? CreatorKind.Physical
            : null;
    }
}
