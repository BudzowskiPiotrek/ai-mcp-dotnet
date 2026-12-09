using AI.Tests.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;

namespace AI.Tests.Authentication;

public class ApiKeyAuthenticationTests : IClassFixture<ApiKeyWebApplicationFactory>
{
    private const string ConversationsPath = "/api/v1/conversations";

    private readonly ApiKeyWebApplicationFactory _factory;

    public ApiKeyAuthenticationTests(ApiKeyWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task RequestWithoutApiKey_ReturnsProblemDetailsUnauthorized()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateClient();

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync($"{ConversationsPath}/{Guid.NewGuid()}");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status401Unauthorized, problem.Status);
    }

    [Fact]
    public async Task RequestWithInvalidApiKey_ReturnsUnauthorized()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(ApiKeyWebApplicationFactory.HeaderName, "invalid-key");

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync($"{ConversationsPath}/{Guid.NewGuid()}");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task RequestWithValidApiKey_IsAuthorized()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateAuthenticatedClient();

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync($"{ConversationsPath}/{Guid.NewGuid()}");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Health_RemainsPublic()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateClient();

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync("/health");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
