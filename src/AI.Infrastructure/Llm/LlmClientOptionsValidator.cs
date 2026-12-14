using Microsoft.Extensions.Options;

namespace AI.Infrastructure.Llm;

public sealed class LlmClientOptionsValidator : IValidateOptions<LlmClientOptions>
{
    public ValidateOptionsResult Validate(string? name, LlmClientOptions options)
    {
        var failures = new List<string>();

        if (options.TimeoutSeconds is < 1 or > 300)
        {
            failures.Add("Llm:TimeoutSeconds must be between 1 and 300.");
        }

        if (options.MaxOutputTokens is < 1 or > 100_000)
        {
            failures.Add("Llm:MaxOutputTokens must be between 1 and 100000.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
