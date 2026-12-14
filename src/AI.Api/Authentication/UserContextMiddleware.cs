using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AI.Application.Context;
using Microsoft.Extensions.Options;

namespace AI.Api.Authentication;

public sealed class UserContextMiddleware
{
    public const string UserIdHeader = "X-User-Id";
    public const string SignatureHeader = "X-User-Signature";

    private readonly RequestDelegate _next;

    public UserContextMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        IOptionsMonitor<ApiKeyAuthenticationOptions> options)
    {
        var userHeader = context.Request.Headers[UserIdHeader].ToString();

        if (string.IsNullOrWhiteSpace(userHeader) ||
            context.User.Identity?.IsAuthenticated != true)
        {
            await _next(context);
            return;
        }

        var client = options
            .Get(ApiKeyAuthenticationOptions.Scheme)
            .Clients
            .FirstOrDefault(candidate =>
                string.Equals(candidate.Name, context.User.Identity.Name, StringComparison.Ordinal));

        var userContext = UserContext.TryCreate(userHeader);

        if (client is null ||
            userContext is null ||
            !IsValidSignature(
                userContext.UserId,
                context.Request.Headers[SignatureHeader].ToString(),
                client.ApiKey))
        {
            await Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Forbidden",
                detail: "The user context is missing or invalid.")
                .ExecuteAsync(context);

            return;
        }

        if (context.User.Identity is ClaimsIdentity identity)
        {
            identity.AddClaim(new Claim(UserContextClaims.UserId, userContext.UserId));
        }

        await _next(context);
    }

    private static bool IsValidSignature(string userId, string signature, string apiKey)
    {
        if (string.IsNullOrWhiteSpace(signature))
        {
            return false;
        }

        try
        {
            var provided = Convert.FromBase64String(signature);
            var expected = HMACSHA256.HashData(
                Encoding.UTF8.GetBytes(apiKey),
                Encoding.UTF8.GetBytes(userId));

            return CryptographicOperations.FixedTimeEquals(provided, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
