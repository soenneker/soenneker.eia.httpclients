using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Eia.HttpClients.Abstract;
using Soenneker.Utils.HttpClientCache.Abstract;

namespace Soenneker.Eia.HttpClients;

public sealed class EiaOpenApiHttpClient : IEiaOpenApiHttpClient
{
    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _config;

    private const string _prodBaseUrl = "https://api.eia.gov";

    public EiaOpenApiHttpClient(IHttpClientCache httpClientCache, IConfiguration config)
    {
        _httpClientCache = httpClientCache;
        _config = config;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        return _httpClientCache.Get(nameof(EiaOpenApiHttpClient), (config: _config, baseUrl: _config["Eia:ClientBaseUrl"] ?? _prodBaseUrl), static state =>
        {
            string? apiKey = state.config["Eia:ApiKey"];
            var origin = new Uri(state.baseUrl);
            return new HttpClientOptions
            {
                BaseAddress = origin,
                AllowAutoRedirect = false,
                DelegatingHandlerFactories = [() => new EiaAuthenticationHandler(origin, apiKey)]
            };
        }, cancellationToken);
    }

    public void Dispose()
    {
        _httpClientCache.RemoveSync(nameof(EiaOpenApiHttpClient));
    }

    public ValueTask DisposeAsync()
    {
        return _httpClientCache.Remove(nameof(EiaOpenApiHttpClient));
    }
}


