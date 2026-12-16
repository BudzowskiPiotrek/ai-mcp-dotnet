using AI.Application.Llm;
using AI.Tests.Llm;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AI.Tests.Infrastructure;

public sealed class AssistantWebApplicationFactory : ApiKeyWebApplicationFactory
{
    public ILlmClient LlmClient { get; set; } = new FakeLlmClient();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ILlmClient>();
            services.AddSingleton(LlmClient);
        });
    }
}
