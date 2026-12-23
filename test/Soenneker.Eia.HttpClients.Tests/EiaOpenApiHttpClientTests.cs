using System;
using System.Net.Http;
using Soenneker.Eia.HttpClients.Abstract;
using Soenneker.Tests.HostedUnit;

namespace Soenneker.Eia.HttpClients.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public sealed class EiaOpenApiHttpClientTests : HostedUnitTest
{
    private readonly IEiaOpenApiHttpClient _httpclient;

    public EiaOpenApiHttpClientTests(Host host) : base(host)
    {
        _httpclient = Resolve<IEiaOpenApiHttpClient>(true);
    }

    [Test]
    public async System.Threading.Tasks.Task UsesProviderOrigin()
    {
        var client = await _httpclient.Get();
        await Assert.That(client.BaseAddress!.AbsoluteUri.TrimEnd('/')).IsEqualTo("https://api.eia.gov");
    }

    [Test]
    public async System.Threading.Tasks.Task RestrictsKeyToConfiguredOrigin()
    {
        var origin = new Uri("https://api.eia.gov/");
        var capture = new CaptureHandler();
        using var client = new HttpClient(new EiaAuthenticationHandler(origin, "test-key") { InnerHandler = capture }) { BaseAddress = origin };
        using HttpResponseMessage response = await client.GetAsync("test?limit=5");
        await Assert.That(capture.Query).IsEqualTo("?limit=5&api_key=test-key");
        using var data = await client.GetAsync("data?data=price&facets=" + Uri.EscapeDataString("""{"stateid":["CA"]}"""));
        await Assert.That(Uri.UnescapeDataString(capture.Query!)).IsEqualTo("?data[]=price&facets[stateid][]=CA&api_key=test-key");
        await Assert.That(() => client.GetAsync("https://example.org/test")).Throws<InvalidOperationException>();
    }
}


