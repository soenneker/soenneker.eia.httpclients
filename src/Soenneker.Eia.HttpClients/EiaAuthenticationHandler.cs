using System;
using System.Net.Http;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.Eia.HttpClients;

internal sealed class EiaAuthenticationHandler(Uri origin, string? apiKey) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Uri uri = request.RequestUri ?? throw new InvalidOperationException("Missing API URI.");
        if (uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo.Length != 0 ||
            Uri.Compare(uri, origin, UriComponents.SchemeAndServer, UriFormat.SafeUnescaped, StringComparison.OrdinalIgnoreCase) != 0)
            throw new InvalidOperationException("Refusing to send credentials outside the configured HTTPS origin.");

        var query = new List<string>();
        bool hasKey = false;
        foreach (string pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = pair.Split('=', 2);
            string name = Uri.UnescapeDataString(parts[0]);
            hasKey |= name.Equals("api_key", StringComparison.OrdinalIgnoreCase);
            // EIA uses bracket notation for array and object query parameters.
            if (name == "data" && parts.Length == 2)
                query.Add("data%5B%5D=" + parts[1]);
            else if (name is "facets" or "sort" && parts.Length == 2 && Uri.UnescapeDataString(parts[1]) is string json && (json.TrimStart().StartsWith('{') || json.TrimStart().StartsWith('[')))
            {
                using var document = JsonDocument.Parse(json);
                Append(query, name, document.RootElement);
            }
            else
                query.Add(pair);
        }
        if (!hasKey && !string.IsNullOrWhiteSpace(apiKey))
            query.Add("api_key=" + Uri.EscapeDataString(apiKey));
        request.RequestUri = new UriBuilder(uri) { Query = string.Join('&', query) }.Uri;
        try
        {
            return await base.SendAsync(request, cancellationToken);
        }
        finally
        {
            request.RequestUri = uri;
        }
    }

    private static void Append(List<string> query, string name, JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
            foreach (var property in value.EnumerateObject())
                Append(query, $"{name}[{property.Name}]", property.Value);
        else if (value.ValueKind == JsonValueKind.Array)
        {
            int index = 0;
            foreach (var child in value.EnumerateArray())
                Append(query, child.ValueKind == JsonValueKind.Object ? $"{name}[{index++}]" : name + "[]", child);
        }
        else
            query.Add(Uri.EscapeDataString(name) + "=" + Uri.EscapeDataString(value.ToString()));
    }
}
