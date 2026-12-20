using AI.Application.Assistant;
using AI.Application.Conversations;
using AI.Application.Documents;
using AI.Application.Rag;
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

        return services;
    }
}