using System.Net;

namespace Afrishop.Payments.Gateways;

/// <summary>
///     A provider API answer: the status code and the body as text.
/// </summary>
public sealed record GatewayHttpResponse(HttpStatusCode StatusCode, string Body)
{
    public bool IsSuccess => (int)StatusCode is >= 200 and < 300;
}

/// <summary>
///     HTTP for gateway adapters, so a plugin needs only System.Net.Http types. One pooled client with a timeout;
///     network failures surface as <see cref="HttpRequestException" /> or <see cref="TaskCanceledException" />.
/// </summary>
public interface IGatewayHttpClient
{
    Task<GatewayHttpResponse> Send(HttpRequestMessage request, CancellationToken cancellationToken = default);
}

public sealed class GatewayHttpClient(IHttpClientFactory factory) : IGatewayHttpClient
{
    public const string Name = "Afrishop.Payments.Gateways";

    public async Task<GatewayHttpResponse> Send(HttpRequestMessage request, CancellationToken cancellationToken = default)
    {
        using var response = await factory.CreateClient(Name).SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        return new GatewayHttpResponse(response.StatusCode, body);
    }
}
