using System.Net;
using System.Net.Http.Json;
using AI.Tests.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AI.Tests.Authorization;

public class ScopeAuthorizationTests : IClassFixture<ApiKeyWebApplicationFactory>
{
    private const string ConversationsPath = "/api/v1/conversations";

    private readonly ApiKeyWebApplicationFactory _factory;

    public ScopeAuthorizationTests(ApiKeyWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task WriteWithoutWriteScope_ReturnsForbiddenProblemDetails()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateReadOnlyClient();

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.PostAsJsonAsync(
            ConversationsPath,
            new { Title = "Not allowed" });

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
    public async Task ReadWithoutReadScope_ReturnsForbidden()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateNoScopesClient();

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync($"{ConversationsPath}/{Guid.NewGuid()}");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ReadWithReadScope_IsAuthorized()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateReadOnlyClient();

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync($"{ConversationsPath}/{Guid.NewGuid()}");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
