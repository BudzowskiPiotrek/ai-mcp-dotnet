using AI.Application.Llm;
using AI.Application.Llm.Dto;
using Microsoft.Extensions.Options;
using System.Text;
using System.Text.Json;

namespace AI.Infrastructure.Llm;

public sealed class GoogleLlmClient : ILlmClient
{
    private readonly HttpClient _httpClient;
    private readonly GoogleLlmOptions _options;

    public GoogleLlmClient(
        HttpClient httpClient,
        IOptions<GoogleLlmOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<LlmResponseDto> CompleteAsync(
        LlmRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new LlmException(
                LlmFailure.NotConfigured,
                "The LLM provider is not configured.");
        }

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));

        var payload = BuildPayload(request);

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, BuildEndpoint())
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };

        httpRequest.Headers.TryAddWithoutValidation("x-goog-api-key", _options.ApiKey);

        try
        {
            using var response = await _httpClient.SendAsync(
                httpRequest,
                HttpCompletionOption.ResponseHeadersRead,
                timeoutSource.Token);

            if (!response.IsSuccessStatusCode)
            {
                throw new LlmException(
                    LlmFailure.ProviderError,
                    "The LLM provider returned an error.");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(timeoutSource.Token);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: timeoutSource.Token);

            var content = ExtractContent(document);

            if (string.IsNullOrWhiteSpace(content))
            {
                throw new LlmException(
                    LlmFailure.InvalidResponse,
                    "The LLM provider returned an invalid response.");
            }

            return new LlmResponseDto(content);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new LlmException(
                LlmFailure.Timeout,
                "The LLM provider request timed out.");
        }
        catch (JsonException)
        {
            throw new LlmException(
                LlmFailure.InvalidResponse,
                "The LLM provider returned an invalid response.");
        }
        catch (HttpRequestException)
        {
            throw new LlmException(
                LlmFailure.ProviderError,
                "The LLM provider returned an error.");
        }
    }

    private string BuildEndpoint()
    {
        var model = _options.Model.Trim();

        if (model.StartsWith("models/", StringComparison.Ordinal))
        {
            model = model["models/".Length..];
        }

        return $"{_options.BaseUrl.TrimEnd('/')}/models/{Uri.EscapeDataString(model)}:generateContent";
    }

    private string BuildPayload(LlmRequestDto request)
    {
        var payload = new Dictionary<string, object>
        {
            ["contents"] = new[]
            {
                new
                {
                    role = "user",
                    parts = new[] { new { text = request.Prompt } }
                }
            },
            ["generationConfig"] = new
            {
                maxOutputTokens = _options.MaxOutputTokens
            }
        };

        if (!string.IsNullOrWhiteSpace(request.SystemPrompt))
        {
            payload["systemInstruction"] = new
            {
                parts = new[] { new { text = request.SystemPrompt } }
            };
        }

        return JsonSerializer.Serialize(payload);
    }

    private static string? ExtractContent(JsonDocument document)
    {
        if (!document.RootElement.TryGetProperty("candidates", out var candidates) ||
            candidates.ValueKind != JsonValueKind.Array ||
            candidates.GetArrayLength() == 0)
        {
            return null;
        }

        if (!candidates[0].TryGetProperty("content", out var content) ||
            content.ValueKind != JsonValueKind.Object ||
            !content.TryGetProperty("parts", out var parts) ||
            parts.ValueKind != JsonValueKind.Array ||
            parts.GetArrayLength() == 0)
        {
            return null;
        }

        var builder = new StringBuilder();

        foreach (var part in parts.EnumerateArray())
        {
            if (part.ValueKind != JsonValueKind.Object ||
                !part.TryGetProperty("text", out var text) ||
                text.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            builder.Append(text.GetString());
        }

        return builder.ToString();
    }
}
