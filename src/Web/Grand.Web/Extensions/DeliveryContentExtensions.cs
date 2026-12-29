using System.Net;
using System.Text.RegularExpressions;

namespace Grand.Web.Extensions;

public static partial class DeliveryContentExtensions
{
    //on encoded text: an address ends at a space or at an encoded quote or angle bracket
    [GeneratedRegex(@"https?://(?:(?!&quot;|&#39;|&lt;|&gt;)[^\s<])+", RegexOptions.IgnoreCase)]
    private static partial Regex Link();

    /// <summary>
    ///     The creator's plain text as HTML: encoded, its web addresses made links and its line breaks kept
    /// </summary>
    public static string ToDeliveryHtml(this string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var encoded = WebUtility.HtmlEncode(text.Trim());
        var linked = Link().Replace(encoded, m =>
        {
            //a full stop or bracket after an address belongs to the sentence
            var url = m.Value.TrimEnd('.', ',', ';', ':', '!', '?', ')', ']');
            return $"<a href=\"{url}\" target=\"_blank\" rel=\"noopener noreferrer nofollow\">{url}</a>{m.Value[url.Length..]}";
        });
        return linked.ReplaceLineEndings("<br>");
    }
}
