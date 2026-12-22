using AI.Application.Assistant;
using Microsoft.Extensions.Options;

namespace AI.Infrastructure.Assistant;

public sealed class AssistantOptionsValidator : IValidateOptions<AssistantOptions>
{
    public ValidateOptionsResult Validate(string? name, AssistantOptions options)
    {
        if (options.MaxToolIterations is < 1 or > 20)
        {
            return ValidateOptionsResult.Fail(
                "Assistant:MaxToolIterations must be between 1 and 20.");
        }

        return ValidateOptionsResult.Success;
    }
}
