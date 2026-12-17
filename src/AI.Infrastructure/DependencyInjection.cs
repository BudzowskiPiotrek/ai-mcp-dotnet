using AI.Application.Conversations;
using AI.Application.Embeddings;
using AI.Application.Llm;
using AI.Infrastructure.Conversations;
using AI.Infrastructure.Embeddings;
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
        // Conversation services ----------------------------------------------------------------
        services.AddSingleton<IConversationRepository, InMemoryConversationRepository>();

        // LLM services -------------------------------------------------------------------------
        services.AddOptions<LlmClientOptions>()
                .Bind(configuration.GetSection(LlmClientOptions.SectionName))
                .ValidateOnStart();

        services.AddSingleton<IValidateOptions<LlmClientOptions>, LlmClientOptionsValidator>();
        services.AddSingleton<ILlmClient, OpenAiLlmClient>();

        // Embedding services -------------------------------------------------------------------
        services.AddOptions<EmbeddingClientOptions>()
                .Bind(configuration.GetSection(EmbeddingClientOptions.SectionName))
                .ValidateOnStart();

        services.AddSingleton<IValidateOptions<EmbeddingClientOptions>, EmbeddingClientOptionsValidator>();
        services.AddSingleton<IEmbeddingGenerator, OpenAiEmbeddingGenerator>();

        // Shared Http Client -------------------------------------------------------------------
        services.AddSingleton(_ => new HttpClient
        {
            Timeout = Timeout.InfiniteTimeSpan
        });

        return services;
    }
}
