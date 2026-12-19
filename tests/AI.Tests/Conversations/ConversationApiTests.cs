using AI.Application.Conversations.Dto;
using System.Net;
using System.Net.Http.Json;
using AI.Application.Conversations;
using AI.Tests.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AI.Tests.Conversations;

public class ConversationApiTests : IClassFixture<ApiKeyWebApplicationFactory>
{
    private const string BasePath = "/api/v1/conversations";

    private readonly ApiKeyWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ConversationApiTests(ApiKeyWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateAuthenticatedClient();
    }

    [Fact]
    public async Task Create_ReturnsCreatedWithLocation()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var title = "  First conversation  ";

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await _client.PostAsJsonAsync(
            BasePath,
            new { Title = title });

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var conversation = await response.Content.ReadFromJsonAsync<ConversationDto>();

        Assert.NotNull(conversation);
        Assert.NotEqual(Guid.Empty, conversation.Id);
        Assert.Equal("First conversation", conversation.Title);
        Assert.NotEqual(default, conversation.CreatedAt);
        Assert.EndsWith(
            $"{BasePath}/{conversation.Id}",
            response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task GetById_ReturnsExistingConversation()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var created = await CreateConversationAsync("Conversation to retrieve");

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await _client.GetAsync($"{BasePath}/{created.Id}");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var conversation = await response.Content.ReadFromJsonAsync<ConversationDto>();

        Assert.NotNull(conversation);
        Assert.Equal(created, conversation);
    }

    [Fact]
    public async Task GetById_ReturnsProblemDetailsWhenNotFound()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var id = Guid.NewGuid();

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await _client.GetAsync($"{BasePath}/{id}");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status404NotFound, problem.Status);
    }

    [Fact]
    public async Task Create_ReturnsProblemDetailsWhenTitleIsInvalid()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var invalidTitle = "   ";

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await _client.PostAsJsonAsync(
            BasePath,
            new { Title = invalidTitle });

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.NotNull(problem);
        Assert.NotEmpty(problem.Errors);
        Assert.Contains(problem.Errors.Keys, key =>
            string.Equals(key, "Title", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetById_ReturnsNotFoundForAnotherUser()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var created = await CreateConversationAsync("Conversation owned by another user");
        using var anotherUserClient = _factory.CreateAuthenticatedClient("another-user");

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await anotherUserClient.GetAsync($"{BasePath}/{created.Id}");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<ConversationDto> CreateConversationAsync(string title)
    {
        var response = await _client.PostAsJsonAsync(
            BasePath,
            new { Title = title });

        response.EnsureSuccessStatusCode();

        var conversation = await response.Content.ReadFromJsonAsync<ConversationDto>();

        return Assert.IsType<ConversationDto>(conversation);
    }
}
