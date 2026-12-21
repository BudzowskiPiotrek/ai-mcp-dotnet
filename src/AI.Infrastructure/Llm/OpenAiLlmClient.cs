using AI.Application.Llm;
using AI.Application.Llm.Dto;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace AI.Infrastructure.Llm;

public sealed class OpenAiLlmClient : ILlmClient
{
    #region Fields
    private readonly HttpClient _httpClient;
    private readonly OpenAiLlmOptions _options;
    #endregion

    #region Constructors
    public OpenAiLlmClient(
        HttpClient httpClient,
        IOptions<OpenAiLlmOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }
    #endregion

    #region Methods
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

            var llmResponse = ExtractResponse(document);

            if (!llmResponse.IsValid)
            {
                throw new LlmException(
                    LlmFailure.InvalidResponse,
                    "The LLM provider returned an invalid response.");
            }

            return llmResponse;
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
    #endregion

    #region Private Methods
    private string BuildEndpoint()
    {
        return $"{_options.BaseUrl.TrimEnd('/')}/chat/completions";
    }

    private string BuildPayload(LlmRequestDto request)
    {
        var payload = new Dictionary<string, object?>
        {
            ["model"] = _options.Model,
            ["messages"] = request.Messages.Select(BuildMessage).ToList(),
            ["max_tokens"] = _options.MaxOutputTokens
        };

        if (request.Tools is { Count: > 0 } tools)
        {
            payload["tools"] = tools.Select(BuildTool).ToList();
        }

        return JsonSerializer.Serialize(payload);
    }

    private static Dictionary<string, object?> BuildMessage(LlmMessageDto message)
    {
        var result = new Dictionary<string, object?>
        {
            ["role"] = message.Role switch
            {
                LlmRole.System => "system",
                LlmRole.User => "user",
                LlmRole.Assistant => "assistant",
                LlmRole.Tool => "tool",
                _ => throw new ArgumentOutOfRangeException(
                    nameof(message),
                    "Unsupported LLM message role.")
            }
        };

        switch (message.Role)
        {
            case LlmRole.System:
            case LlmRole.User:
                result["content"] = message.Content ?? string.Empty;
                break;

            case LlmRole.Assistant:
                result["content"] = message.Content;

                if (message.ToolUses is { Count: > 0 } toolUses)
                {
                    result["tool_calls"] = toolUses
                        .Select(toolUse => new Dictionary<string, object?>
                        {
                            ["id"] = toolUse.Id,
                            ["type"] = "function",
                            ["function"] = new Dictionary<string, object?>
                            {
                                ["name"] = toolUse.Name,
                                ["arguments"] = toolUse.ArgumentsJson
                            }
                        })
                        .ToList();
                }
                break;

            case LlmRole.Tool:
                result["tool_call_id"] = message.ToolCallId ?? string.Empty;
                result["content"] = message.Content ?? string.Empty;
                break;
        }

        return result;
    }

    private static Dictionary<string, object?> BuildTool(LlmToolDto tool)
    {
        return new Dictionary<string, object?>
        {
            ["type"] = "function",
            ["function"] = new Dictionary<string, object?>
            {
                ["name"] = tool.Name,
                ["description"] = tool.Description,
                ["parameters"] = ParseJson(tool.ParametersJsonSchema)
            }
        };
    }

    private static JsonElement ParseJson(string json)
    {
        using var document = JsonDocument.Parse(
            string.IsNullOrWhiteSpace(json) ? "{}" : json);

        return document.RootElement.Clone();
    }

    private static LlmResponseDto ExtractResponse(JsonDocument document)
    {
        if (!document.RootElement.TryGetProperty("choices", out var choices) ||
            choices.ValueKind != JsonValueKind.Array ||
            choices.GetArrayLength() == 0 ||
            choices[0].ValueKind != JsonValueKind.Object ||
            !choices[0].TryGetProperty("message", out var message) ||
            message.ValueKind != JsonValueKind.Object)
        {
            return new LlmResponseDto(null);
        }

        var content = message.TryGetProperty("content", out var contentElement) &&
                      contentElement.ValueKind == JsonValueKind.String
            ? contentElement.GetString()
            : null;

        return new LlmResponseDto(content, ExtractToolUses(message));
    }

    private static List<LlmToolUseDto> ExtractToolUses(JsonElement message)
    {
        var toolUses = new List<LlmToolUseDto>();

        if (!message.TryGetProperty("tool_calls", out var toolCalls) ||
            toolCalls.ValueKind != JsonValueKind.Array)
        {
            return toolUses;
        }

        foreach (var toolCall in toolCalls.EnumerateArray())
        {
            if (toolCall.ValueKind != JsonValueKind.Object ||
                !toolCall.TryGetProperty("id", out var idElement) ||
                idElement.ValueKind != JsonValueKind.String ||
                !toolCall.TryGetProperty("function", out var functionElement) ||
                functionElement.ValueKind != JsonValueKind.Object ||
                !functionElement.TryGetProperty("name", out var nameElement) ||
                nameElement.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            var id = idElement.GetString();
            var name = nameElement.GetString();

            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            var arguments = functionElement.TryGetProperty("arguments", out var argumentsElement) &&
                            argumentsElement.ValueKind == JsonValueKind.String
                ? argumentsElement.GetString() ?? "{}"
                : "{}";

            toolUses.Add(new LlmToolUseDto(id, name, arguments));
        }

        return toolUses;
    }
    #endregion
}
