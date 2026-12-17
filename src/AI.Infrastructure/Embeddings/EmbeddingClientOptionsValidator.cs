using Microsoft.Extensions.Options;

namespace AI.Infrastructure.Embeddings;

public sealed class EmbeddingClientOptionsValidator : IValidateOptions<EmbeddingClientOptions>
{
    public ValidateOptionsResult Validate(string? name, EmbeddingClientOptions options)
    {
        var failures = new List<string>();

        if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri) ||
            (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps))
        {
            failures.Add("Embeddings:BaseUrl must be an absolute HTTP or HTTPS URL.");
        }

        if (string.IsNullOrWhiteSpace(options.Model))
        {
            failures.Add("Embeddings:Model is required.");
        }

        if (options.TimeoutSeconds is < 1 or > 300)
        {
            failures.Add("Embeddings:TimeoutSeconds must be between 1 and 300.");
        }

        if (options.ExpectedDimensions is < 1 or > 3072)
        {
            failures.Add("Embeddings:ExpectedDimensions must be between 1 and 3072.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
