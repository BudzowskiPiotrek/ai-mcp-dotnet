using System.Net;
using System.Net.Http.Json;
using AI.Tests.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AI.Tests.Context;

public class UserContextTests : IClassFixture<ApiKeyWebApplicationFactory>
{
    private const string ConversationsPath = "/api/v1/conversations";

    private readonly ApiKeyWebApplicationFactory _factory;

    public UserContextTests(ApiKeyWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task RequestWithoutUserHeaders_ReturnsForbiddenProblemDetails()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateClientWithApiKey(ApiKeyWebApplicationFactory.FullAccessApiKey);

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync($"{ConversationsPath}/{Guid.NewGuid()}");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status403Forbidden, problem.Status);
    }

    [Fact]
    public async Task RequestWithValidSignature_IsAuthorized()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateAuthenticatedClient("user-123");

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync($"{ConversationsPath}/{Guid.NewGuid()}");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RequestWithoutSignature_ReturnsForbiddenProblemDetails()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateClientWithApiKey(ApiKeyWebApplicationFactory.FullAccessApiKey);
        client.DefaultRequestHeaders.Add(ApiKeyWebApplicationFactory.UserIdHeader, "user-123");

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync($"{ConversationsPath}/{Guid.NewGuid()}");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status403Forbidden, problem.Status);
    }

    [Fact]
    public async Task RequestWithInvalidSignature_ReturnsForbidden()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateClientWithApiKey(
            ApiKeyWebApplicationFactory.FullAccessApiKey);
        client.DefaultRequestHeaders.Add(ApiKeyWebApplicationFactory.UserIdHeader, "user-123");
        client.DefaultRequestHeaders.Add(ApiKeyWebApplicationFactory.SignatureHeader, "not-a-valid-signature");

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync($"{ConversationsPath}/{Guid.NewGuid()}");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task RequestSignedWithAnotherClientKey_ReturnsForbidden()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateClientWithApiKey(
            ApiKeyWebApplicationFactory.FullAccessApiKey);
        const string userId = "user-123";

        client.DefaultRequestHeaders.Add(ApiKeyWebApplicationFactory.UserIdHeader, userId);
        client.DefaultRequestHeaders.Add(ApiKeyWebApplicationFactory.SignatureHeader,
                                         ApiKeyWebApplicationFactory.CreateSignature(userId, ApiKeyWebApplicationFactory.ReadOnlyApiKey));

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync($"{ConversationsPath}/{Guid.NewGuid()}");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
