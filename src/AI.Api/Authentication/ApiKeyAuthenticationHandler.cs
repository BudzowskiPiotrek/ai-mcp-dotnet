using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using AI.Api.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace AI.Api.Authentication;

public sealed class ApiKeyAuthenticationHandler : AuthenticationHandler<ApiKeyAuthenticationOptions>
{
    public ApiKeyAuthenticationHandler(
        IOptionsMonitor<ApiKeyAuthenticationOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(Options.HeaderName, out var provided) ||
            string.IsNullOrWhiteSpace(provided))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var client = FindClient(provided.ToString());

        return Task.FromResult(client is null
            ? AuthenticateResult.Fail("Invalid API key.")
            : AuthenticateResult.Success(CreateTicket(client)));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        return Results.Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Unauthorized",
            detail: "A valid API key is required.")
            .ExecuteAsync(Context);
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        return Results.Problem(
            statusCode: StatusCodes.Status403Forbidden,
            title: "Forbidden",
            detail: "The authenticated consumer does not have the required permission.")
            .ExecuteAsync(Context);
    }

    private ApiKeyClientOptions? FindClient(string providedKey)
    {
        ApiKeyClientOptions? matched = null;

        foreach (var client in Options.Clients)
        {
            if (!string.IsNullOrWhiteSpace(client.ApiKey) &&
                FixedTimeEquals(providedKey, client.ApiKey))
            {
                matched = client;
            }
        }

        return matched;
    }

    private AuthenticationTicket CreateTicket(ApiKeyClientOptions client)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, client.Name)
        };

        claims.AddRange(client.Scopes
            .Where(scope => !string.IsNullOrWhiteSpace(scope))
            .Select(scope => new Claim(ApiScopes.ClaimType, scope)));

        var identity = new ClaimsIdentity(claims, Scheme.Name);

        return new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
    }

    private static bool FixedTimeEquals(string provided, string expected)
    {
        var providedBytes = Encoding.UTF8.GetBytes(provided);
        var expectedBytes = Encoding.UTF8.GetBytes(expected);

        return providedBytes.Length == expectedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes);
    }
}
