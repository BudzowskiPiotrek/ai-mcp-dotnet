using AI.Api.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace AI.Tests.Infrastructure;

public sealed class ApiKeyWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string HeaderName = "X-Api-Key";

    public const string FullAccessClient = "test-full";
    public const string FullAccessApiKey = "test-full-api-key";

    public const string ReadOnlyClient = "test-read-only";
    public const string ReadOnlyApiKey = "test-read-only-api-key";

    public const string NoScopesClient = "test-no-scopes";
    public const string NoScopesApiKey = "test-no-scopes-api-key";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:Clients:0:Name"] = FullAccessClient,
                ["Authentication:Clients:0:ApiKey"] = FullAccessApiKey,
                ["Authentication:Clients:0:Scopes:0"] = ApiScopes.ConversationsRead,
                ["Authentication:Clients:0:Scopes:1"] = ApiScopes.ConversationsWrite,

                ["Authentication:Clients:1:Name"] = ReadOnlyClient,
                ["Authentication:Clients:1:ApiKey"] = ReadOnlyApiKey,
                ["Authentication:Clients:1:Scopes:0"] = ApiScopes.ConversationsRead,

                ["Authentication:Clients:2:Name"] = NoScopesClient,
                ["Authentication:Clients:2:ApiKey"] = NoScopesApiKey
            });
        });
    }

    public HttpClient CreateAuthenticatedClient()
    {
        return CreateClientWithApiKey(FullAccessApiKey);
    }

    public HttpClient CreateReadOnlyClient()
    {
        return CreateClientWithApiKey(ReadOnlyApiKey);
    }

    public HttpClient CreateNoScopesClient()
    {
        return CreateClientWithApiKey(NoScopesApiKey);
    }

    public HttpClient CreateClientWithApiKey(string apiKey)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(HeaderName, apiKey);

        return client;
    }
}
