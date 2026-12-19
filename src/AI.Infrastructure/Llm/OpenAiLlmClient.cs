using AI.Application.Llm;
using AI.Application.Llm.Dto;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace AI.Infrastructure.Llm;

public sealed class OpenAiLlmClient : ILlmClient
{
    private readonly HttpClient _httpClient;
    private readonly LlmClientOptions _options;

    public OpenAiLlmClient(
        HttpClient httpClient,
        IOptions<LlmClientOptions> options)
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

        var messages = new List<object>();

        if (!string.IsNullOrWhiteSpace(request.SystemPrompt))
        {
            messages.Add(new
            {
                role = "system",
                content = request.SystemPrompt
            });
        }

        messages.Add(new
        {
            role = "user",
            content = request.Prompt
        });

        var payload = JsonSerializer.Serialize(new
        {
            model = _options.Model,
            messages,
            max_tokens = _options.MaxOutputTokens
        });

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, BuildEndpoint())
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };

        httpRequest.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", _options.ApiKey);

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
    }

    private string BuildEndpoint()
    {
        return $"{_options.BaseUrl.TrimEnd('/')}/chat/completions";
    }

    private static string? ExtractContent(JsonDocument document)
    {
        if (!document.RootElement.TryGetProperty("choices", out var choices) ||
            choices.ValueKind != JsonValueKind.Array ||
            choices.GetArrayLength() == 0)
        {
            return null;
        }

        var first = choices[0];

        if (!first.TryGetProperty("message", out var message) ||
            !message.TryGetProperty("content", out var content) ||
            content.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return content.GetString();
    }
}
