using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace AI.Tests.Infrastructure;

public sealed class ApiKeyWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string ApiKey = "test-api-key";
    public const string HeaderName = "X-Api-Key";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:ApiKey"] = ApiKey
            });
        });
    }

    public HttpClient CreateAuthenticatedClient()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(HeaderName, ApiKey);

        return client;
    }
}
