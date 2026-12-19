using AI.Application.Embeddings.Dto;
using AI.Application.Embeddings;
using AI.Infrastructure.Embeddings;
using AI.Tests.Llm;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net;
using System.Text.Json;

namespace AI.Tests.Embeddings;

public class OpenAiEmbeddingGeneratorTests
{
    private static OpenAiEmbeddingGenerator CreateGenerator(
        StubHttpMessageHandler handler,
        string apiKey = "test-openai-key",
        int timeoutSeconds = 30,
        int expectedDimensions = 3)
    {
        var options = Options.Create(new EmbeddingClientOptions
        {
            BaseUrl = "https://api.openai.test/v1/",
            Model = "text-embedding-3-small",
            ApiKey = apiKey,
            TimeoutSeconds = timeoutSeconds,
            ExpectedDimensions = expectedDimensions
        });

        return new OpenAiEmbeddingGenerator(new HttpClient(handler), options);
    }

    private static string VectorResponse(int dimensions)
    {
        var values = string.Join(
            ",",
            Enumerable.Range(0, dimensions).Select(value => value.ToString(CultureInfo.InvariantCulture)));

        return $$"""{"data":[{"embedding":[{{values}}]}]}""";
    }

    [Fact]
    public async Task GenerateAsync_SendsOpenAiRequestAndParsesVector()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(StubHttpMessageHandler.JsonResponse(VectorResponse(3))));
        var generator = CreateGenerator(handler);

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await generator.GenerateAsync(new EmbeddingRequestDto("Hola mundo"));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(3, response.Vector.Count);
        Assert.Equal(0f, response.Vector[0]);
        Assert.Equal(2f, response.Vector[2]);
        Assert.NotNull(handler.LastRequest);
        Assert.Equal("https://api.openai.test/v1/embeddings", handler.LastRequest.RequestUri?.ToString());
        Assert.Equal("Bearer", handler.LastRequest.Headers.Authorization?.Scheme);
        Assert.Equal("test-openai-key", handler.LastRequest.Headers.Authorization?.Parameter);

        using var document = JsonDocument.Parse(handler.LastRequestBody!);
        var root = document.RootElement;

        Assert.Equal("text-embedding-3-small", root.GetProperty("model").GetString());
        Assert.Equal("Hola mundo", root.GetProperty("input").GetString());
    }

    [Fact]
    public async Task GenerateAsync_WithUnexpectedDimensions_ThrowsInvalidResponse()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(StubHttpMessageHandler.JsonResponse(VectorResponse(2))));
        var generator = CreateGenerator(handler, expectedDimensions: 3);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<EmbeddingException>(() => generator.GenerateAsync(new EmbeddingRequestDto("Hola")));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(EmbeddingFailure.InvalidResponse, exception.Failure);
    }

    [Fact]
    public async Task GenerateAsync_WithMissingApiKey_ThrowsNotConfigured()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(StubHttpMessageHandler.JsonResponse("{}")));
        var generator = CreateGenerator(handler, apiKey: " ");

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<EmbeddingException>(() => generator.GenerateAsync(new EmbeddingRequestDto("Hola")));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(EmbeddingFailure.NotConfigured, exception.Failure);
        Assert.Null(handler.LastRequest);
    }

    [Fact]
    public async Task GenerateAsync_WithEmptyInput_ThrowsInvalidInput()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(StubHttpMessageHandler.JsonResponse("{}")));
        var generator = CreateGenerator(handler);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<EmbeddingException>(() => generator.GenerateAsync(new EmbeddingRequestDto("   ")));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(EmbeddingFailure.InvalidInput, exception.Failure);
        Assert.Null(handler.LastRequest);
    }

    [Fact]
    public async Task GenerateAsync_WithProviderError_ThrowsProviderError()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(StubHttpMessageHandler.JsonResponse(
                """{"error":{"message":"secret provider detail"}}""",
                HttpStatusCode.TooManyRequests)));
        var generator = CreateGenerator(handler);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<EmbeddingException>(() => generator.GenerateAsync(new EmbeddingRequestDto("Hola")));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(EmbeddingFailure.ProviderError, exception.Failure);
        Assert.DoesNotContain("secret provider detail", exception.Message);
    }

    [Fact]
    public async Task GenerateAsync_WithInvalidJson_ThrowsInvalidResponse()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(StubHttpMessageHandler.JsonResponse("not-json")));
        var generator = CreateGenerator(handler);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<EmbeddingException>(() => generator.GenerateAsync(new EmbeddingRequestDto("Hola")));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(EmbeddingFailure.InvalidResponse, exception.Failure);
    }

    [Fact]
    public async Task GenerateAsync_WithSlowProvider_ThrowsTimeout()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var handler = new StubHttpMessageHandler(async (_, cancellationToken) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);

            return StubHttpMessageHandler.JsonResponse("{}");
        });
        var generator = CreateGenerator(handler, timeoutSeconds: 1);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<EmbeddingException>(() => generator.GenerateAsync(new EmbeddingRequestDto("Hola")));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(EmbeddingFailure.Timeout, exception.Failure);
    }

    [Fact]
    public async Task GenerateAsync_WithCanceledToken_ThrowsOperationCanceled()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(StubHttpMessageHandler.JsonResponse(VectorResponse(3))));
        var generator = CreateGenerator(handler);
        using var cancellation = new CancellationTokenSource();

        await cancellation.CancelAsync();

        //---------------------------------------------------------------------------------------------------------------- Act and Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => generator.GenerateAsync(new EmbeddingRequestDto("Hola"), cancellation.Token));
    }
}
