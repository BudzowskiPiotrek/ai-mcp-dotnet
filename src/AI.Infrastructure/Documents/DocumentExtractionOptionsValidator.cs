using Microsoft.Extensions.Options;

namespace AI.Infrastructure.Documents;

public sealed class DocumentExtractionOptionsValidator : IValidateOptions<DocumentExtractionOptions>
{
    public ValidateOptionsResult Validate(string? name, DocumentExtractionOptions options)
    {
        if (options.MaxCharacters is < 1 or > 10_000_000)
        {
            return ValidateOptionsResult.Fail("Ingestion:MaxCharacters must be between 1 and 10000000.");
        }

        return ValidateOptionsResult.Success;
    }
}
