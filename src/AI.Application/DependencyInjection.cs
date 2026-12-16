using AI.Application.Assistant;
using AI.Application.Conversations;
using Microsoft.Extensions.DependencyInjection;

namespace AI.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ConversationService>();
        services.AddScoped<AssistantService>();

        return services;
    }
}