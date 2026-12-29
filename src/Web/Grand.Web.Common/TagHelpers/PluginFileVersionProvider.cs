using Grand.SharedKernel.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.FileProviders;
using System.Security.Cryptography;

namespace Grand.Web.Common.TagHelpers;

/// <summary>
///     Versions plugin assets (/Plugins/...) by content hash, which the framework provider cannot
///     do because it only sees the web root. Plugin files are cached for a year, so without a
///     version a changed theme stylesheet would not reach returning visitors.
/// </summary>
public sealed class PluginFileVersionProvider : IFileVersionProvider, IDisposable
{
    private static readonly string Prefix = $"/{CommonPath.Plugins}/";

    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly IFileVersionProvider _inner;
    private readonly IFileProvider? _plugins;

    public PluginFileVersionProvider(IFileVersionProvider inner, IFileProvider? plugins)
    {
        _inner = inner;
        _plugins = plugins;
    }

    public string AddFileVersionToPath(PathString requestPathBase, string path)
    {
        if (_plugins == null || !path.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) ||
            path.IndexOfAny(['?', '#']) >= 0)
            return _inner.AddFileVersionToPath(requestPathBase, path);

        return _cache.GetOrCreate(path, entry =>
        {
            var relative = path[Prefix.Length..];
            entry.AddExpirationToken(_plugins.Watch(relative));
            var file = _plugins.GetFileInfo(relative);
            if (!file.Exists || file.IsDirectory) return path;

            using var stream = file.CreateReadStream();
            return $"{path}?v={WebEncoders.Base64UrlEncode(SHA256.HashData(stream))}";
        })!;
    }

    public void Dispose() => _cache.Dispose();
}
