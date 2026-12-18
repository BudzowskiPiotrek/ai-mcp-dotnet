using System.Net;
using System.Net.Http.Json;
using AI.Tests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AI.Tests;

public class ApiTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly ApiWebApplicationFactory _factory;

    public ApiTests(ApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Health_ReturnsHealthy()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateClient();

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync("/health");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task OpenApi_IsAvailableInDevelopment()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var factory = _factory.WithWebHostBuilder(builder =>
            builder.UseEnvironment("Development"));
        using var client = factory.CreateClient();

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync("/openapi/v1.json");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("\"openapi\"", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UnknownRoute_ReturnsProblemDetails()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var client = _factory.CreateClient();

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.GetAsync("/ruta-inexistente");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status404NotFound, problem.Status);
    }
}
