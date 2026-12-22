using AI.Application.Llm;
using AI.Application.Llm.Dto;
using AI.Infrastructure.Llm;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace AI.Tests.Llm;

public class GoogleLlmClientTests
{
    private static GoogleLlmClient CreateClient(
        StubHttpMessageHandler handler,
        string apiKey = "test-google-key")
    {
        var options = Options.Create(new GoogleLlmOptions
        {
            BaseUrl = "https://generativelanguage.test/v1beta/",
            Model = "gemini-3.5-flash",
            ApiKey = apiKey,
            TimeoutSeconds = 60,
            MaxOutputTokens = 512
        });

        return new GoogleLlmClient(new HttpClient(handler), options);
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
    public async Task CompleteAsync_WithMessagesAndTools_SendsGooglePayloadAndParsesText()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        const string responseBody = """
            {
              "candidates": [
                {
                  "content": {
                    "parts": [
                      { "text": "Hola " },
                      { "text": "mundo" }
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
                new LlmMessageDto(LlmRole.Assistant, null, [new LlmToolUseDto("call_1", "text_statistics", """{"text":"hola mundo"}""", "opaque-signature")]),
                new LlmMessageDto(LlmRole.Tool, """{"words":2}""", ToolCallId: "call_1", ToolName: "text_statistics")], [tool]);

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.CompleteAsync(request);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal("Hola mundo", response.Content);
        Assert.True(response.IsValid);
        Assert.Empty(response.ToolUses!);

        Assert.NotNull(handler.LastRequest);
        Assert.Equal("https://generativelanguage.test/v1beta/models/gemini-3.5-flash:generateContent", handler.LastRequest.RequestUri?.ToString());
        Assert.Equal("test-google-key", handler.LastRequest.Headers.GetValues("x-goog-api-key").Single());

        using var document = JsonDocument.Parse(handler.LastRequestBody!);
        var root = document.RootElement;

        Assert.Equal("Usa herramientas si hace falta.", root.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString());

        var contents = root.GetProperty("contents");
        Assert.Equal(3, contents.GetArrayLength());

        Assert.Equal("user", contents[0].GetProperty("role").GetString());
        Assert.Equal("¿Cuántas palabras tiene hola mundo?", contents[0].GetProperty("parts")[0].GetProperty("text").GetString());

        var assistantContent = contents[1];
        Assert.Equal("model", assistantContent.GetProperty("role").GetString());

        var assistantPart = assistantContent.GetProperty("parts")[0];
        var functionCall = assistantPart.GetProperty("functionCall");
        Assert.Equal("text_statistics", functionCall.GetProperty("name").GetString());
        Assert.Equal("hola mundo", functionCall.GetProperty("args").GetProperty("text").GetString());
        Assert.Equal("opaque-signature", assistantPart.GetProperty("thoughtSignature").GetString());

        var toolContent = contents[2];
        Assert.Equal("user", toolContent.GetProperty("role").GetString());

        var functionResponse = toolContent.GetProperty("parts")[0].GetProperty("functionResponse");
        Assert.Equal("text_statistics", functionResponse.GetProperty("name").GetString());
        Assert.Equal("""{"words":2}""", functionResponse.GetProperty("response").GetProperty("result").GetString());

        var declaration = root.GetProperty("tools")[0].GetProperty("functionDeclarations")[0];
        Assert.Equal("text_statistics", declaration.GetProperty("name").GetString());
        Assert.Equal("Cuenta palabras y caracteres.", declaration.GetProperty("description").GetString());
        Assert.Equal("object", declaration.GetProperty("parameters").GetProperty("type").GetString());
    }

    [Fact]
    public async Task CompleteAsync_WithFunctionCall_ParsesToolUse()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        const string responseBody = """
            {
              "candidates": [
                {
                  "content": {
                    "parts": [
                      {
                        "functionCall": {
                          "name": "text_statistics",
                          "args": { "text": "hola mundo" }
                        },
                        "thoughtSignature": "opaque-signature"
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

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.CompleteAsync(CreateRequest("¿Cuántas palabras tiene hola mundo?"));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Null(response.Content);
        Assert.True(response.IsValid);

        var toolUse = Assert.Single(response.ToolUses!);
        Assert.Equal("call_1", toolUse.Id);
        Assert.Equal("text_statistics", toolUse.Name);
        Assert.Equal("opaque-signature", toolUse.ThoughtSignature);

        using var arguments = JsonDocument.Parse(toolUse.ArgumentsJson);
        Assert.Equal("hola mundo", arguments.RootElement.GetProperty("text").GetString());
    }

    [Fact]
    public async Task CompleteAsync_WithMissingApiKey_ThrowsNotConfigured()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(StubHttpMessageHandler.JsonResponse("{}")));
        var client = CreateClient(handler, apiKey: " ");

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<LlmException>(() => client.CompleteAsync(CreateRequest()));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(LlmFailure.NotConfigured, exception.Failure);
        Assert.Null(handler.LastRequest);
    }
}
