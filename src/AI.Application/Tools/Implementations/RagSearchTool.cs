using AI.Application.Llm.Dto;
using AI.Application.Rag;
using AI.Application.Tools.Dto;
using System.Text.Json;

namespace AI.Application.Tools.Implementations;

public sealed class RagSearchTool : IAssistantTool
{
    private const string ParametersJsonSchema = """
        {
          "type": "object",
          "properties": {
            "query": {
              "type": "string",
              "description": "Question or query to search for in the indexed documentation."
            }
          },
          "required": ["query"]
        }
        """;

    private readonly RagService _ragService;

    public RagSearchTool(RagService ragService)
    {
        _ragService = ragService;
    }

    public LlmToolDto Definition { get; } = new(
        "rag_search",
        "Searches the indexed documentation for relevant fragments.",
        ParametersJsonSchema);

    public async Task<ToolResultDto> ExecuteAsync(
        string argumentsJson,
        CancellationToken cancellationToken = default)
    {
        var query = ParseQuery(argumentsJson);
        var retrieval = await _ragService.RetrieveAsync(
            query,
            cancellationToken: cancellationToken);
        var content = JsonSerializer.Serialize(retrieval);

        return new ToolResultDto(content, retrieval.Sources);
    }

    private static string ParseQuery(string argumentsJson)
    {
        if (string.IsNullOrWhiteSpace(argumentsJson))
        {
            throw new ArgumentException("Tool arguments cannot be empty.", nameof(argumentsJson));
        }

        try
        {
            using var document = JsonDocument.Parse(argumentsJson);

            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty("query", out var queryElement) ||
                queryElement.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(queryElement.GetString()))
            {
                throw new ArgumentException(
                    "Tool arguments must include a non-empty string 'query'.",
                    nameof(argumentsJson));
            }

            return queryElement.GetString()!;
        }
        catch (JsonException exception)
        {
            throw new ArgumentException(
                "Tool arguments are not valid JSON.",
                nameof(argumentsJson),
                exception);
        }
    }
}
