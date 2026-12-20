using AI.Application.Rag;
using Microsoft.Extensions.Options;

namespace AI.Infrastructure.Rag;

public sealed class RagOptionsValidator : IValidateOptions<RagOptions>
{
    public ValidateOptionsResult Validate(string? name, RagOptions options)
    {
        if (options.TopK is < 1 or > 20)
        {
            return ValidateOptionsResult.Fail("Rag:TopK must be between 1 and 20.");
        }

        if (!double.IsFinite(options.MinSimilarity) ||
            options.MinSimilarity is < 0 or > 1)
        {
            return ValidateOptionsResult.Fail("Rag:MinSimilarity must be between 0 and 1.");
        }

        if (options.MaxContextCharacters is < 1 or > 50_000)
        {
            return ValidateOptionsResult.Fail("Rag:MaxContextCharacters must be between 1 and 50000.");
        }

        return ValidateOptionsResult.Success;
    }
}
