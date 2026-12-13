using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Kiota.Http.HttpClientLibrary;
using Soenneker.Extensions.Configuration;
using Soenneker.Extensions.ValueTask;
using Soenneker.LinkedIn.HttpClients.Abstract;
using Soenneker.LinkedIn.OpenApiClientUtil.Abstract;
using Soenneker.LinkedIn.OpenApiClient;
using Soenneker.Kiota.GenericAuthenticationProvider;
using Soenneker.Utils.AsyncSingleton;

namespace Soenneker.LinkedIn.OpenApiClientUtil;

///<inheritdoc cref="ILinkedInOpenApiClientUtil"/>
public sealed class LinkedInOpenApiClientUtil : ILinkedInOpenApiClientUtil
{
    private readonly AsyncSingleton<LinkedInOpenApiClient> _client;

    public LinkedInOpenApiClientUtil(ILinkedInOpenApiHttpClient httpClientUtil, IConfiguration configuration)
    {
        _client = new AsyncSingleton<LinkedInOpenApiClient>((httpClientUtil, configuration), static async (state, token) =>
        {
            var (clientProvider, config) = ((ILinkedInOpenApiHttpClient, IConfiguration))state;
            HttpClient httpClient = await clientProvider.Get(token).NoSync();

            var apiKey = config.GetStringStrict("LinkedIn:AccessToken");
            string authHeaderName = config["LinkedIn:AuthHeaderName"] ?? "Authorization";
            string authHeaderValueTemplate = config["LinkedIn:AuthHeaderValueTemplate"] ?? "Bearer {token}";
            string authHeaderValue = authHeaderValueTemplate.Replace("{token}", apiKey, StringComparison.Ordinal);

            var requestAdapter = new HttpClientRequestAdapter(new GenericAuthenticationProvider(headerName: authHeaderName, headerValue: authHeaderValue),
                httpClient: httpClient);

            return new LinkedInOpenApiClient(requestAdapter);
        });
    }

    public ValueTask<LinkedInOpenApiClient> Get(CancellationToken cancellationToken = default)
    {
        return _client.Get(cancellationToken);
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    public ValueTask DisposeAsync()
    {
        return _client.DisposeAsync();
    }
}
