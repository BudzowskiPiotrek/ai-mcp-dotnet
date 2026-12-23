using AI.Application.Assistant;
using AI.Application.Conversations;
using AI.Application.Documents;
using AI.Application.Embeddings;
using AI.Application.Llm;
using AI.Application.Rag;
using AI.Application.Tools;
using AI.Application.Vectors;
using AI.Infrastructure.Assistant;
using AI.Infrastructure.Conversations;
using AI.Infrastructure.Documents;
using AI.Infrastructure.Embeddings;
using AI.Infrastructure.Llm;
using AI.Infrastructure.Persistence;
using AI.Infrastructure.Persistence.Context;
using AI.Infrastructure.Rag;
using AI.Infrastructure.Tools;
using AI.Infrastructure.Vectors;
using Microsoft.EntityFrameworkCore;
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
        // PostgreSQL ---------------------------------------------------------------------------
        services.AddOptions<PostgresOptions>()
                .Bind(configuration.GetSection(PostgresOptions.SectionName))
                .ValidateOnStart();

        services.AddSingleton<IValidateOptions<PostgresOptions>, PostgresOptionsValidator>();

        services.AddDbContext<ConversationDbContext>((serviceProvider, options) =>
        {
            var postgres = serviceProvider.GetRequiredService<IOptions<PostgresOptions>>().Value;

            options.UseNpgsql(postgres.Postgres);
        });

        // Conversation services ----------------------------------------------------------------
        services.AddScoped<IConversationRepository, EfConversationRepository>();

        // Vector storage -----------------------------------------------------------------------
        services.AddScoped<IVectorStore, PostgresVectorStore>();

        // RAG ----------------------------------------------------------------------------------
        services.AddOptions<RagOptions>()
                .Bind(configuration.GetSection(RagOptions.SectionName))
                .ValidateOnStart();

        services.AddSingleton<IValidateOptions<RagOptions>, RagOptionsValidator>();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<RagOptions>>().Value);

        // Assistant tools ----------------------------------------------------------------------
        services.AddOptions<ToolsOptions>()
                .Bind(configuration.GetSection(ToolsOptions.SectionName))
                .ValidateOnStart();

        services.AddSingleton<IValidateOptions<ToolsOptions>, ToolsOptionsValidator>();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<ToolsOptions>>().Value);

        services.AddOptions<AssistantOptions>()
                .Bind(configuration.GetSection(AssistantOptions.SectionName))
                .ValidateOnStart();

        services.AddSingleton<IValidateOptions<AssistantOptions>, AssistantOptionsValidator>();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<AssistantOptions>>().Value);

        // Document ingestion -------------------------------------------------------------------
        services.AddOptions<DocumentExtractionOptions>()
                .Bind(configuration.GetSection(DocumentExtractionOptions.SectionName))
                .ValidateOnStart();

        services.AddSingleton<IValidateOptions<DocumentExtractionOptions>, DocumentExtractionOptionsValidator>();
        services.AddSingleton<IDocumentTextExtractor, PlainTextDocumentTextExtractor>();

        // LLM services -------------------------------------------------------------------------
        var provider = configuration["Llm:Provider"];

        if (string.IsNullOrWhiteSpace(provider))
        {
            provider = "OpenAI";
        }

        switch (provider.Trim().ToLowerInvariant())
        {
            case "openai":
                services.AddOptions<OpenAiLlmOptions>()
                        .Bind(configuration.GetSection(OpenAiLlmOptions.SectionName))
                        .ValidateOnStart();

                services.AddSingleton<IValidateOptions<OpenAiLlmOptions>, OpenAiLlmOptionsValidator>();
                services.AddSingleton<ILlmClient, OpenAiLlmClient>();
                break;

            case "google":
                services.AddOptions<GoogleLlmOptions>()
                        .Bind(configuration.GetSection(GoogleLlmOptions.SectionName))
                        .ValidateOnStart();

                services.AddSingleton<IValidateOptions<GoogleLlmOptions>, GoogleLlmOptionsValidator>();
                services.AddSingleton<ILlmClient, GoogleLlmClient>();
                break;

            default:
                throw new InvalidOperationException(
                    "Llm:Provider must be 'OpenAI' or 'Google'.");
        }

        // Embedding services -------------------------------------------------------------------
        services.AddOptions<EmbeddingClientOptions>()
                .Bind(configuration.GetSection(EmbeddingClientOptions.SectionName))
                .ValidateOnStart();

        services.AddSingleton<IValidateOptions<EmbeddingClientOptions>, EmbeddingClientOptionsValidator>();
        services.AddSingleton<IEmbeddingGenerator, ClientEmbeddingGenerator>();

        // Shared Http Client -------------------------------------------------------------------
        services.AddSingleton(_ => new HttpClient
        {
            Timeout = Timeout.InfiniteTimeSpan
        });

        return services;
    }
}
