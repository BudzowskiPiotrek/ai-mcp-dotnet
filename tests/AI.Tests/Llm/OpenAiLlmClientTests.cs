using AI.Application.Llm.Dto;
using System.Net;
using System.Text.Json;
using AI.Application.Llm;
using AI.Infrastructure.Llm;
using Microsoft.Extensions.Options;

namespace AI.Tests.Llm;

public class OpenAiLlmClientTests
{
    private static OpenAiLlmClient CreateClient(
        StubHttpMessageHandler handler,
        string apiKey = "test-openai-key",
        int timeoutSeconds = 60)
    {
        var options = Options.Create(new LlmClientOptions
        {
            BaseUrl = "https://api.openai.test/v1/",
            Model = "gpt-4o-mini",
            ApiKey = apiKey,
            TimeoutSeconds = timeoutSeconds,
            MaxOutputTokens = 512
        });

        return new OpenAiLlmClient(new HttpClient(handler), options);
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
        var response = await client.CompleteAsync(new LlmRequestDto("Hola", "Responde en español"));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal("Hola desde OpenAI", response.Content);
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

        var messages = root.GetProperty("messages");
        Assert.Equal(2, messages.GetArrayLength());
        Assert.Equal("system", messages[0].GetProperty("role").GetString());
        Assert.Equal("Responde en español", messages[0].GetProperty("content").GetString());
        Assert.Equal("user", messages[1].GetProperty("role").GetString());
        Assert.Equal("Hola", messages[1].GetProperty("content").GetString());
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
            client.CompleteAsync(new LlmRequestDto("Hola")));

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
            client.CompleteAsync(new LlmRequestDto("Hola")));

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
            client.CompleteAsync(new LlmRequestDto("Hola")));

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
            client.CompleteAsync(new LlmRequestDto("Hola"), cancellation.Token));
    }
}
