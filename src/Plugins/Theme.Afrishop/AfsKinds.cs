using Grand.Domain.Catalog;

namespace Theme.Afrishop;

/// <summary>
///     The icons that stand for a kind of product: a small one on its badge and a large one where it has no picture
/// </summary>
public static class AfsKinds
{
    public static string Icon(CreatorKind? kind) => kind switch {
        CreatorKind.Content => "bi-link-45deg",
        CreatorKind.Physical => "bi-box-seam",
        CreatorKind.Course or CreatorKind.Membership => "bi-mortarboard",
        CreatorKind.Ticket => "bi-ticket-perforated",
        CreatorKind.Booking => "bi-calendar-check",
        _ => "bi-download"
    };

    /// <summary>
    ///     What the platform sells, as the landing page and the header's Features menu list it: courses and memberships
    ///     are one entry
    /// </summary>
    public static IReadOnlyList<(string Key, CreatorKind[] Kinds)> Groups { get; } = [
        ("File", [CreatorKind.File]),
        ("Content", [CreatorKind.Content]),
        ("Course", [CreatorKind.Course, CreatorKind.Membership]),
        ("Ticket", [CreatorKind.Ticket]),
        ("Booking", [CreatorKind.Booking]),
        ("Physical", [CreatorKind.Physical])
    ];

    public static bool IsAvailable(this (string Key, CreatorKind[] Kinds) group) => group.Kinds.Any(x => x.IsAvailable());

    public static string TileIcon(CreatorKind? kind) => kind switch {
        null or CreatorKind.File => "bi-file-earmark-arrow-down",
        _ => Icon(kind)
    };
}
