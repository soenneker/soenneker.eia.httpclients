using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Threading;

namespace Soenneker.Eia.HttpClients.Abstract;

/// <summary>
/// A .NET thread-safe singleton HttpClient for Eia.
/// </summary>
public interface IEiaOpenApiHttpClient : IDisposable, IAsyncDisposable
{
    /// <summary>Returns the shared HTTP client for Eia requests with optional Eia:ApiKey authentication.</summary>
    ValueTask<HttpClient> Get(CancellationToken cancellationToken = default);
}


