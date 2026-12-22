using AI.Application.Assistant.Dto;
using AI.Application.Conversations.Dto;
using AI.Application.Llm;
using AI.Application.Llm.Dto;
using AI.Tests.Infrastructure;
using AI.Tests.Llm;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;

namespace AI.Tests.Assistant;

public class AssistantApiTests : IClassFixture<AssistantWebApplicationFactory>
{
    private const string ConversationsPath = "/api/v1/conversations";
    private const string AssistantPath = "/api/v1/assistant/query";

    private readonly AssistantWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public AssistantApiTests(AssistantWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateAuthenticatedClient();
    }

    [Fact]
    public async Task Query_ReturnsAnswerFromLlm()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var conversation = await CreateConversationAsync("Assistant conversation");

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await _client.PostAsJsonAsync(AssistantPath, new { ConversationId = conversation.Id, Prompt = "Hello assistant" });

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<AssistantResponseDto>();

        Assert.NotNull(result);
        Assert.Equal(conversation.Id, result.ConversationId);
        Assert.Equal("Response to: Hello assistant", result.Answer);
        Assert.NotEqual(default, result.CreatedAt);

        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("sources", body);
    }

    [Fact]
    public async Task Query_ReturnsNotFoundForAnotherUserConversation()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var conversation = await CreateConversationAsync("Private assistant conversation");
        using var anotherClient = _factory.CreateAuthenticatedClient("another-user");

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await anotherClient.PostAsJsonAsync(AssistantPath, new { ConversationId = conversation.Id, Prompt = "Hello" });

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Query_WithEmptyPrompt_ReturnsValidationProblemDetails()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var conversation = await CreateConversationAsync("Validation conversation");

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await _client.PostAsJsonAsync(AssistantPath, new { ConversationId = conversation.Id, Prompt = "   " });

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        var problem = System.Text.Json.JsonSerializer.Deserialize<ProblemDetails>(body, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Assert.Equal(StatusCodes.Status400BadRequest, problem?.Status);
    }

    [Fact]
    public async Task Query_WhenOrchestratorRejectsTool_ReturnsSafeProblemDetails()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var factory = new AssistantWebApplicationFactory
        {
            LlmClient = new StubLlmClient((_, _) => Task.FromResult(new LlmResponseDto(null, [new LlmToolUseDto("call_1", "unavailable_tool", "{}")])))
        };
        using var client = factory.CreateAuthenticatedClient();
        var createResponse = await client.PostAsJsonAsync(ConversationsPath, new { Title = "Orchestrator failure" });
        createResponse.EnsureSuccessStatusCode();
        var conversation = await createResponse.Content.ReadFromJsonAsync<ConversationDto>();

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.PostAsJsonAsync(
            AssistantPath,
            new { ConversationId = conversation!.Id, Prompt = "Hello" });

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("unavailable_tool", body);
        var problem = System.Text.Json.JsonSerializer.Deserialize<ProblemDetails>(body, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Assert.Equal(StatusCodes.Status502BadGateway, problem?.Status);
        Assert.Equal("The assistant could not complete the request.", problem?.Detail);
    }

    [Theory]
    [InlineData(LlmFailure.NotConfigured, HttpStatusCode.ServiceUnavailable, StatusCodes.Status503ServiceUnavailable)]
    [InlineData(LlmFailure.Timeout, HttpStatusCode.GatewayTimeout, StatusCodes.Status504GatewayTimeout)]
    [InlineData(LlmFailure.ProviderError, HttpStatusCode.BadGateway, StatusCodes.Status502BadGateway)]
    [InlineData(LlmFailure.InvalidResponse, HttpStatusCode.BadGateway, StatusCodes.Status502BadGateway)]
    public async Task Query_WhenLlmFails_ReturnsSafeProblemDetails(
        LlmFailure failure,
        HttpStatusCode expectedStatus,
        int expectedProblemStatus)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var factory = new AssistantWebApplicationFactory
        {
            LlmClient = new StubLlmClient((_, _) => throw new LlmException(failure, "Sensitive provider detail"))
        };
        using var client = factory.CreateAuthenticatedClient();
        var createResponse = await client.PostAsJsonAsync(ConversationsPath, new { Title = $"Failure {failure}" });
        createResponse.EnsureSuccessStatusCode();
        var conversation = await createResponse.Content.ReadFromJsonAsync<ConversationDto>();

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.PostAsJsonAsync(AssistantPath, new { ConversationId = conversation!.Id, Prompt = "Hello" });

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Sensitive provider detail", body);
        var problem = System.Text.Json.JsonSerializer.Deserialize<ProblemDetails>(body, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Assert.Equal(expectedProblemStatus, problem?.Status);
    }

    private async Task<ConversationDto> CreateConversationAsync(string title)
    {
        var response = await _client.PostAsJsonAsync(ConversationsPath, new { Title = title });
        response.EnsureSuccessStatusCode();
        var conversation = await response.Content.ReadFromJsonAsync<ConversationDto>();

        return Assert.IsType<ConversationDto>(conversation);
    }
}
