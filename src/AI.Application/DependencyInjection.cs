using AI.Application.Assistant;
using AI.Application.Conversations;
using AI.Application.Documents;
using AI.Application.Rag;
using AI.Application.Tools;
using AI.Application.Tools.Implementations;
using Microsoft.Extensions.DependencyInjection;

namespace AI.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ConversationService>();
        services.AddScoped<AssistantService>();
        services.AddScoped<DocumentIngestionService>();
        services.AddScoped<RagService>();
        services.AddScoped<IAssistantTool, RagSearchTool>();
        services.AddScoped<IAssistantTool, EstimateOneRepMaxTool>();
        services.AddScoped<AssistantToolRegistry>();
        services.AddScoped<AssistantOrchestrator>();

        return services;
    }
}