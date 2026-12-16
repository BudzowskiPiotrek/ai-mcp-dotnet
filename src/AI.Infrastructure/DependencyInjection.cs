using AI.Application.Conversations;
using AI.Application.Llm;
using AI.Infrastructure.Conversations;
using AI.Infrastructure.Llm;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AI.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IConversationRepository, InMemoryConversationRepository>();

        services.AddOptions<LlmClientOptions>()
                .Bind(configuration.GetSection(LlmClientOptions.SectionName))
                .ValidateOnStart();

        services.AddSingleton<IValidateOptions<LlmClientOptions>, LlmClientOptionsValidator>();

        services.AddSingleton(_ => new HttpClient
        {
            Timeout = Timeout.InfiniteTimeSpan
        });
        services.AddSingleton<ILlmClient, OpenAiLlmClient>();

        return services;
    }
}
