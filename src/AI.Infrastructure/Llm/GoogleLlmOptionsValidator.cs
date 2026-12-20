using Microsoft.Extensions.Options;

namespace AI.Infrastructure.Llm;

public sealed class GoogleLlmOptionsValidator : IValidateOptions<GoogleLlmOptions>
{
    public ValidateOptionsResult Validate(string? name, GoogleLlmOptions options)
    {
        var failures = new List<string>();

        if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri) ||
            (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps))
        {
            failures.Add("Llm:Google:BaseUrl must be an absolute HTTP or HTTPS URL.");
        }

        if (string.IsNullOrWhiteSpace(options.Model))
        {
            failures.Add("Llm:Google:Model is required.");
        }

        if (options.TimeoutSeconds is < 1 or > 300)
        {
            failures.Add("Llm:Google:TimeoutSeconds must be between 1 and 300.");
        }

        if (options.MaxOutputTokens is < 1 or > 100_000)
        {
            failures.Add("Llm:Google:MaxOutputTokens must be between 1 and 100000.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
