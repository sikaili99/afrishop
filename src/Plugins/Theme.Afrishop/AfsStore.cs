namespace Theme.Afrishop;

/// <summary>
///     The creator whose store a page belongs to. The page puts it in ViewData["AfsStore"] and the header
///     then shows that creator instead of the marketplace navigation.
/// </summary>
public sealed record AfsStore(string Name, string Url, string? PictureUrl);
