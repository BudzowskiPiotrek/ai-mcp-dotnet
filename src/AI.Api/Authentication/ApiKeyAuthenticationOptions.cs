using Microsoft.AspNetCore.Authentication;

namespace AI.Api.Authentication;

public sealed class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions
{
    public const string Scheme = "ApiKey";
    public const string DefaultHeaderName = "X-Api-Key";

    public string HeaderName { get; set; } = DefaultHeaderName;

    public List<ApiKeyClientOptions> Clients { get; set; } = [];
}

public sealed class ApiKeyClientOptions
{
    public string Name { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    public string[] Scopes { get; set; } = [];
}
