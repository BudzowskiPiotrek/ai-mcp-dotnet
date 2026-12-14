using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using AI.Tests.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AI.Tests.Context;

public class UserContextTests : IClassFixture<ApiKeyWebApplicationFactory>
{
    private const string ConversationsPath = "/api/v1/conversations";
    private const string UserIdHeader = "X-User-Id";
    private const string SignatureHeader = "X-User-Signature";

    private readonly ApiKeyWebApplicationFactory _factory;

    public UserContextTests(ApiKeyWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task RequestWithoutUserHeaders_IsAuthorized()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateAuthenticatedClient();

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync($"{ConversationsPath}/{Guid.NewGuid()}");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RequestWithValidSignature_IsAuthorized()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateAuthenticatedClient();
        const string userId = "user-123";

        client.DefaultRequestHeaders.Add(UserIdHeader, userId);
        client.DefaultRequestHeaders.Add(
            SignatureHeader,
            Sign(userId, ApiKeyWebApplicationFactory.FullAccessApiKey));

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync($"{ConversationsPath}/{Guid.NewGuid()}");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RequestWithoutSignature_ReturnsForbiddenProblemDetails()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateAuthenticatedClient();
        client.DefaultRequestHeaders.Add(UserIdHeader, "user-123");

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync($"{ConversationsPath}/{Guid.NewGuid()}");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status403Forbidden, problem.Status);
    }

    [Fact]
    public async Task RequestWithInvalidSignature_ReturnsForbidden()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateAuthenticatedClient();
        client.DefaultRequestHeaders.Add(UserIdHeader, "user-123");
        client.DefaultRequestHeaders.Add(SignatureHeader, "not-a-valid-signature");

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync($"{ConversationsPath}/{Guid.NewGuid()}");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task RequestSignedWithAnotherClientKey_ReturnsForbidden()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateAuthenticatedClient();
        const string userId = "user-123";

        client.DefaultRequestHeaders.Add(UserIdHeader, userId);
        client.DefaultRequestHeaders.Add(
            SignatureHeader,
            Sign(userId, ApiKeyWebApplicationFactory.ReadOnlyApiKey));

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync($"{ConversationsPath}/{Guid.NewGuid()}");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static string Sign(string userId, string apiKey)
    {
        var signature = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(apiKey),
            Encoding.UTF8.GetBytes(userId));

        return Convert.ToBase64String(signature);
    }
}
