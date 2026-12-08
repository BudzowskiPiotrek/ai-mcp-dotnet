using AI.Application.Conversations;
using Microsoft.Extensions.DependencyInjection;

namespace AI.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ConversationService>();

        return services;
    }
}
