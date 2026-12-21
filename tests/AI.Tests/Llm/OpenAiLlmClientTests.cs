using AI.Application.Llm;
using AI.Application.Llm.Dto;
using AI.Infrastructure.Llm;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text.Json;

namespace AI.Tests.Llm;

public class OpenAiLlmClientTests
{
    private static OpenAiLlmClient CreateClient(
        StubHttpMessageHandler handler,
        string apiKey = "test-openai-key",
        int timeoutSeconds = 60)
    {
        var options = Options.Create(new OpenAiLlmOptions
        {
            BaseUrl = "https://api.openai.test/v1/",
            Model = "gpt-4o-mini",
            ApiKey = apiKey,
            TimeoutSeconds = timeoutSeconds,
            MaxOutputTokens = 512
        });

        return new OpenAiLlmClient(new HttpClient(handler), options);
    }

    private static LlmRequestDto CreateRequest(string prompt = "Hola", string? systemPrompt = null)
    {
        var messages = new List<LlmMessageDto>();

        if (!string.IsNullOrWhiteSpace(systemPrompt))
        {
            messages.Add(new LlmMessageDto(LlmRole.System, systemPrompt));
        }

        messages.Add(new LlmMessageDto(LlmRole.User, prompt));

        return new LlmRequestDto(messages);
    }

    [Fact]
    public async Task CompleteAsync_SendsOpenAiRequestAndParsesResponse()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        const string responseBody = """
            {
              "choices": [
                { "message": { "role": "assistant", "content": "Hola desde OpenAI" } }
              ]
            }
            """;
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(StubHttpMessageHandler.JsonResponse(responseBody)));
        var client = CreateClient(handler);

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.CompleteAsync(CreateRequest("Hola", "Responde en español"));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal("Hola desde OpenAI", response.Content);
        Assert.True(response.IsValid);
        Assert.NotNull(handler.LastRequest);
        Assert.Equal(
            "https://api.openai.test/v1/chat/completions",
            handler.LastRequest.RequestUri?.ToString());
        Assert.Equal("Bearer", handler.LastRequest.Headers.Authorization?.Scheme);
        Assert.Equal("test-openai-key", handler.LastRequest.Headers.Authorization?.Parameter);

        using var document = JsonDocument.Parse(handler.LastRequestBody!);
        var root = document.RootElement;

        Assert.Equal("gpt-4o-mini", root.GetProperty("model").GetString());
        Assert.Equal(512, root.GetProperty("max_tokens").GetInt32());
        Assert.False(root.TryGetProperty("tools", out _));

        var messages = root.GetProperty("messages");
        Assert.Equal(2, messages.GetArrayLength());
        Assert.Equal("system", messages[0].GetProperty("role").GetString());
        Assert.Equal("Responde en español", messages[0].GetProperty("content").GetString());
        Assert.Equal("user", messages[1].GetProperty("role").GetString());
        Assert.Equal("Hola", messages[1].GetProperty("content").GetString());
    }

    [Fact]
    public async Task CompleteAsync_WithToolsAndToolHistory_SendsToolPayloadAndParsesToolUse()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        const string responseBody = """
            {
              "choices": [
                {
                  "message": {
                    "role": "assistant",
                    "content": null,
                    "tool_calls": [
                      {
                        "id": "call_2",
                        "type": "function",
                        "function": {
                          "name": "text_statistics",
                          "arguments": "{\"text\":\"hola mundo\"}"
                        }
                      }
                    ]
                  }
                }
              ]
            }
            """;
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(StubHttpMessageHandler.JsonResponse(responseBody)));
        var client = CreateClient(handler);
        var tool = new LlmToolDto(
            "text_statistics",
            "Cuenta palabras y caracteres.",
            """{"type":"object","properties":{"text":{"type":"string"}},"required":["text"]}""");
        var request = new LlmRequestDto(
            [
                new LlmMessageDto(LlmRole.System, "Usa herramientas si hace falta."),
                new LlmMessageDto(LlmRole.User, "¿Cuántas palabras tiene hola mundo?"),
                new LlmMessageDto(
                    LlmRole.Assistant,
                    null,
                    [new LlmToolUseDto("call_1", "text_statistics", """{"text":"hola mundo"}""")]),
                new LlmMessageDto(
                    LlmRole.Tool,
                    """{"words":2}""",
                    ToolCallId: "call_1",
                    ToolName: "text_statistics")
            ],
            [tool]);

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.CompleteAsync(request);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Null(response.Content);
        Assert.True(response.IsValid);

        var toolUse = Assert.Single(response.ToolUses!);
        Assert.Equal("call_2", toolUse.Id);
        Assert.Equal("text_statistics", toolUse.Name);
        Assert.Equal("""{"text":"hola mundo"}""", toolUse.ArgumentsJson);

        using var document = JsonDocument.Parse(handler.LastRequestBody!);
        var root = document.RootElement;

        var messages = root.GetProperty("messages");
        Assert.Equal(4, messages.GetArrayLength());

        var assistantMessage = messages[2];
        Assert.Equal("assistant", assistantMessage.GetProperty("role").GetString());
        Assert.Equal(JsonValueKind.Null, assistantMessage.GetProperty("content").ValueKind);

        var sentToolCall = assistantMessage.GetProperty("tool_calls")[0];
        Assert.Equal("call_1", sentToolCall.GetProperty("id").GetString());
        Assert.Equal("function", sentToolCall.GetProperty("type").GetString());
        Assert.Equal("text_statistics", sentToolCall.GetProperty("function").GetProperty("name").GetString());
        Assert.Equal(
            """{"text":"hola mundo"}""",
            sentToolCall.GetProperty("function").GetProperty("arguments").GetString());

        var toolMessage = messages[3];
        Assert.Equal("tool", toolMessage.GetProperty("role").GetString());
        Assert.Equal("call_1", toolMessage.GetProperty("tool_call_id").GetString());
        Assert.Equal("""{"words":2}""", toolMessage.GetProperty("content").GetString());

        var sentTool = root.GetProperty("tools")[0];
        Assert.Equal("function", sentTool.GetProperty("type").GetString());

        var function = sentTool.GetProperty("function");
        Assert.Equal("text_statistics", function.GetProperty("name").GetString());
        Assert.Equal("Cuenta palabras y caracteres.", function.GetProperty("description").GetString());
        Assert.Equal("object", function.GetProperty("parameters").GetProperty("type").GetString());
    }

    [Fact]
    public async Task CompleteAsync_WithoutContentOrToolUses_ThrowsInvalidResponse()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        const string responseBody = """
            {
              "choices": [
                { "message": { "role": "assistant", "content": null } }
              ]
            }
            """;
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(StubHttpMessageHandler.JsonResponse(responseBody)));
        var client = CreateClient(handler);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<LlmException>(() =>
            client.CompleteAsync(CreateRequest()));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(LlmFailure.InvalidResponse, exception.Failure);
    }

    [Fact]
    public async Task CompleteAsync_WithMissingApiKey_ThrowsNotConfigured()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(StubHttpMessageHandler.JsonResponse("{}")));
        var client = CreateClient(handler, apiKey: " ");

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<LlmException>(() =>
            client.CompleteAsync(CreateRequest()));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(LlmFailure.NotConfigured, exception.Failure);
        Assert.Null(handler.LastRequest);
    }

    [Fact]
    public async Task CompleteAsync_WithProviderError_ThrowsProviderError()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(StubHttpMessageHandler.JsonResponse(
                """{"error":{"message":"secret provider detail"}}""",
                HttpStatusCode.TooManyRequests)));
        var client = CreateClient(handler);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<LlmException>(() =>
            client.CompleteAsync(CreateRequest()));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(LlmFailure.ProviderError, exception.Failure);
        Assert.DoesNotContain("secret provider detail", exception.Message);
    }

    [Fact]
    public async Task CompleteAsync_WithSlowProvider_ThrowsTimeout()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var handler = new StubHttpMessageHandler(async (_, cancellationToken) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);

            return StubHttpMessageHandler.JsonResponse("{}");
        });
        var client = CreateClient(handler, timeoutSeconds: 1);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<LlmException>(() =>
            client.CompleteAsync(CreateRequest()));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(LlmFailure.Timeout, exception.Failure);
    }

    [Fact]
    public async Task CompleteAsync_WithCanceledToken_ThrowsOperationCanceled()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(StubHttpMessageHandler.JsonResponse("{}")));
        var client = CreateClient(handler);
        using var cancellation = new CancellationTokenSource();

        await cancellation.CancelAsync();

        //---------------------------------------------------------------------------------------------------------------- Act and Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.CompleteAsync(CreateRequest(), cancellation.Token));
    }
}
