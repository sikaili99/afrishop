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

public static class CreatorKindExtensions
{
    /// <summary>
    ///     The kinds a creator can pick when adding a product
    /// </summary>
    public static IReadOnlyList<CreatorKind> Available { get; } = [CreatorKind.File, CreatorKind.Content];

    public static bool IsAvailable(this CreatorKind kind) => Available.Contains(kind);

    public static bool IsDownloaded(this CreatorKind kind) => kind == CreatorKind.File;

    public static bool IsShipped(this CreatorKind kind) => kind == CreatorKind.Physical;

    /// <summary>
    ///     Sets what follows from the product's kind: a file is downloaded and only physical goods are shipped
    /// </summary>
    public static void ApplyCreatorKind(this Product product)
    {
        product.IsDownload = product.CreatorKind.IsDownloaded();
        product.IsShipEnabled = product.CreatorKind.IsShipped();
    }
}
