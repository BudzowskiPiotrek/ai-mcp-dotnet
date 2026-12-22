using AI.Application.Llm;
using AI.Application.Llm.Dto;
using Microsoft.Extensions.Options;
using System.Text;
using System.Text.Json;

namespace AI.Infrastructure.Llm;

public sealed class GoogleLlmClient : ILlmClient
{
    #region Fields
    private readonly HttpClient _httpClient;
    private readonly GoogleLlmOptions _options;
    #endregion

    #region Constructors
    public GoogleLlmClient(
        HttpClient httpClient,
        IOptions<GoogleLlmOptions> options)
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
        //// for debugging purposes only
        //Console.WriteLine("=== GOOGLE REQUEST ===");
        //Console.WriteLine(payload);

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

            var body = await response.Content.ReadAsStringAsync(timeoutSource.Token);
            //// for debugging purposes only
            //Console.WriteLine("=== GOOGLE RESPONSE ===");
            //Console.WriteLine(body);

            if (!response.IsSuccessStatusCode)
            {
                throw new LlmException(
                    LlmFailure.ProviderError,
                    "The LLM provider returned an error.");
            }

            using var document = JsonDocument.Parse(body);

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
        catch (HttpRequestException)
        {
            throw new LlmException(
                LlmFailure.ProviderError,
                "The LLM provider returned an error.");
        }
    }
    #endregion

    #region Private Methods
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
        var contents = new List<Dictionary<string, object?>>();
        var systemParts = new List<Dictionary<string, object?>>();

        foreach (var message in request.Messages)
        {
            switch (message.Role)
            {
                case LlmRole.System:
                    if (!string.IsNullOrWhiteSpace(message.Content))
                    {
                        systemParts.Add(new Dictionary<string, object?>
                        {
                            ["text"] = message.Content
                        });
                    }
                    break;

                case LlmRole.User:
                    contents.Add(new Dictionary<string, object?>
                    {
                        ["role"] = "user",
                        ["parts"] = new[]
                        {
                            new Dictionary<string, object?>
                            {
                                ["text"] = message.Content ?? string.Empty
                            }
                        }
                    });
                    break;

                case LlmRole.Assistant:
                    contents.Add(BuildAssistantContent(message));
                    break;

                case LlmRole.Tool:
                    contents.Add(BuildToolResponseContent(message));
                    break;

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(request),
                        "Unsupported LLM message role.");
            }
        }

        var payload = new Dictionary<string, object?>
        {
            ["contents"] = contents,
            ["generationConfig"] = new Dictionary<string, object?>
            {
                ["maxOutputTokens"] = _options.MaxOutputTokens
            }
        };

        if (systemParts.Count > 0)
        {
            payload["systemInstruction"] = new Dictionary<string, object?>
            {
                ["parts"] = systemParts
            };
        }

        if (request.Tools is { Count: > 0 } tools)
        {
            payload["tools"] = new[]
            {
                new Dictionary<string, object?>
                {
                    ["functionDeclarations"] = tools
                        .Select(BuildToolDeclaration)
                        .ToList()
                }
            };
        }

        return JsonSerializer.Serialize(payload);
    }

    private static Dictionary<string, object?> BuildAssistantContent(LlmMessageDto message)
    {
        var parts = new List<Dictionary<string, object?>>();

        if (!string.IsNullOrWhiteSpace(message.Content))
        {
            parts.Add(new Dictionary<string, object?>
            {
                ["text"] = message.Content
            });
        }

        if (message.ToolUses is { Count: > 0 } toolUses)
        {
            foreach (var toolUse in toolUses)
            {
                var part = new Dictionary<string, object?>
                {
                    ["functionCall"] = new Dictionary<string, object?>
                    {
                        ["name"] = toolUse.Name,
                        ["args"] = ParseJson(toolUse.ArgumentsJson)
                    }
                };

                if (!string.IsNullOrWhiteSpace(toolUse.ThoughtSignature))
                {
                    part["thoughtSignature"] = toolUse.ThoughtSignature;
                }

                parts.Add(part);
            }
        }

        if (parts.Count == 0)
        {
            parts.Add(new Dictionary<string, object?>
            {
                ["text"] = string.Empty
            });
        }

        return new Dictionary<string, object?>
        {
            ["role"] = "model",
            ["parts"] = parts
        };
    }

    private static Dictionary<string, object?> BuildToolResponseContent(LlmMessageDto message)
    {
        return new Dictionary<string, object?>
        {
            ["role"] = "user",
            ["parts"] = new[]
            {
                new Dictionary<string, object?>
                {
                    ["functionResponse"] = new Dictionary<string, object?>
                    {
                        ["name"] = message.ToolName ?? string.Empty,
                        ["response"] = new Dictionary<string, object?>
                        {
                            ["result"] = message.Content ?? string.Empty
                        }
                    }
                }
            }
        };
    }

    private static Dictionary<string, object?> BuildToolDeclaration(LlmToolDto tool)
    {
        return new Dictionary<string, object?>
        {
            ["name"] = tool.Name,
            ["description"] = tool.Description,
            ["parameters"] = ParseJson(tool.ParametersJsonSchema)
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
        if (!document.RootElement.TryGetProperty("candidates", out var candidates) ||
            candidates.ValueKind != JsonValueKind.Array ||
            candidates.GetArrayLength() == 0 ||
            candidates[0].ValueKind != JsonValueKind.Object ||
            !candidates[0].TryGetProperty("content", out var content) ||
            content.ValueKind != JsonValueKind.Object ||
            !content.TryGetProperty("parts", out var parts) ||
            parts.ValueKind != JsonValueKind.Array)
        {
            return new LlmResponseDto(null);
        }

        var text = new StringBuilder();
        var toolUses = new List<LlmToolUseDto>();

        foreach (var part in parts.EnumerateArray())
        {
            if (part.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            if (part.TryGetProperty("text", out var textElement) &&
                textElement.ValueKind == JsonValueKind.String)
            {
                text.Append(textElement.GetString());
            }

            if (!part.TryGetProperty("functionCall", out var functionCall) ||
                functionCall.ValueKind != JsonValueKind.Object ||
                !functionCall.TryGetProperty("name", out var nameElement) ||
                nameElement.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            var name = nameElement.GetString();

            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            var arguments = functionCall.TryGetProperty("args", out var argsElement) &&
                            argsElement.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined)
                ? argsElement.GetRawText()
                : "{}";

            var thoughtSignature = part.TryGetProperty("thoughtSignature", out var signatureElement) &&
                                   signatureElement.ValueKind == JsonValueKind.String &&
                                   !string.IsNullOrWhiteSpace(signatureElement.GetString())
                ? signatureElement.GetString()
                : null;

            toolUses.Add(new LlmToolUseDto(
                $"call_{toolUses.Count + 1}",
                name,
                arguments,
                thoughtSignature));
        }

        var responseContent = text.Length > 0 ? text.ToString() : null;

        return new LlmResponseDto(responseContent, toolUses);
    }
    #endregion
}
