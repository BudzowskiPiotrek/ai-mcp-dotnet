using System.Security.Cryptography;
using System.Text;
using AI.Api.Authorization;
using AI.Application.Conversations;
using AI.Tests.Conversations;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AI.Tests.Infrastructure;

public class ApiKeyWebApplicationFactory : ApiWebApplicationFactory
{
    public const string HeaderName = "X-Api-Key";
    public const string UserIdHeader = "X-User-Id";
    public const string SignatureHeader = "X-User-Signature";

    public const string DefaultUserId = "test-user-123";

    public const string FullAccessClient = "test-full";
    public const string FullAccessApiKey = "test-full-api-key";

    public const string ReadOnlyClient = "test-read-only";
    public const string ReadOnlyApiKey = "test-read-only-api-key";

    public const string NoScopesClient = "test-no-scopes";
    public const string NoScopesApiKey = "test-no-scopes-api-key";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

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

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IConversationRepository>();
            services.AddSingleton<IConversationRepository, InMemoryConversationRepository>();
        });
    }

    public HttpClient CreateAuthenticatedClient(string userId = DefaultUserId)
    {
        return CreateClientWithUser(FullAccessApiKey, userId);
    }

    public HttpClient CreateReadOnlyClient(string userId = DefaultUserId)
    {
        return CreateClientWithUser(ReadOnlyApiKey, userId);
    }

    public HttpClient CreateNoScopesClient(string userId = DefaultUserId)
    {
        return CreateClientWithUser(NoScopesApiKey, userId);
    }

    public HttpClient CreateClientWithApiKey(string apiKey)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(HeaderName, apiKey);

        return client;
    }

    public HttpClient CreateClientWithUser(string apiKey, string userId)
    {
        var client = CreateClientWithApiKey(apiKey);

        client.DefaultRequestHeaders.Add(UserIdHeader, userId);
        client.DefaultRequestHeaders.Add(
            SignatureHeader,
            CreateSignature(userId, apiKey));

        return client;
    }

    public static string CreateSignature(string userId, string apiKey)
    {
        var signature = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(apiKey),
            Encoding.UTF8.GetBytes(userId));

        return Convert.ToBase64String(signature);
    }
}
