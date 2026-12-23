using AI.Application.Embeddings.Dto;
using AI.Application.Embeddings;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace AI.Infrastructure.Embeddings;

public sealed class ClientEmbeddingGenerator : IEmbeddingGenerator
{
    private readonly HttpClient _httpClient;
    private readonly EmbeddingClientOptions _options;

    public ClientEmbeddingGenerator(
        HttpClient httpClient,
        IOptions<EmbeddingClientOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<EmbeddingResponseDto> GenerateAsync(
        EmbeddingRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Input))
        {
            throw new EmbeddingException(
                EmbeddingFailure.InvalidInput,
                "The embedding input is required.");
        }

        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new EmbeddingException(
                EmbeddingFailure.NotConfigured,
                "The embedding provider is not configured.");
        }

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));

        var payload = JsonSerializer.Serialize(new
        {
            model = _options.Model,
            input = request.Input
        });

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, BuildEndpoint())
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };

        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);

        try
        {
            using var response = await _httpClient.SendAsync(
                httpRequest,
                HttpCompletionOption.ResponseHeadersRead,
                timeoutSource.Token);

            if (!response.IsSuccessStatusCode)
            {
                throw new EmbeddingException(
                    EmbeddingFailure.ProviderError,
                    "The embedding provider returned an error.");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(timeoutSource.Token);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: timeoutSource.Token);

            var vector = ExtractVector(document);

            if (vector is null || vector.Count != _options.ExpectedDimensions)
            {
                throw new EmbeddingException(
                    EmbeddingFailure.InvalidResponse,
                    "The embedding provider returned an invalid response.");
            }

            return new EmbeddingResponseDto(vector);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new EmbeddingException(
                EmbeddingFailure.Timeout,
                "The embedding provider request timed out.");
        }
        catch (JsonException)
        {
            throw new EmbeddingException(
                EmbeddingFailure.InvalidResponse,
                "The embedding provider returned an invalid response.");
        }
    }

    private string BuildEndpoint()
    {
        return $"{_options.BaseUrl.TrimEnd('/')}/embeddings";
    }

    private static List<float>? ExtractVector(JsonDocument document)
    {
        if (!document.RootElement.TryGetProperty("data", out var data) ||
            data.ValueKind != JsonValueKind.Array ||
            data.GetArrayLength() == 0)
        {
            return null;
        }

        if (!data[0].TryGetProperty("embedding", out var embedding) ||
            embedding.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var vector = new List<float>(embedding.GetArrayLength());

        foreach (var item in embedding.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Number || !item.TryGetSingle(out var value))
            {
                return null;
            }

            vector.Add(value);
        }

        return vector;
    }
}
