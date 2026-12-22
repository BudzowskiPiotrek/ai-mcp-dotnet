using AI.Application.Llm.Dto;
using AI.Application.Tools.Dto;
using System.Text.Json;

namespace AI.Application.Tools.Implementations;

public sealed class EstimateOneRepMaxTool : IAssistantTool
{
    private const int MinRepetitions = 1;
    private const int MaxRepetitions = 10;
    private const string FormulaName = "Brzycki";

    private const string ParametersJsonSchema = """
        {
          "type": "object",
          "properties": {
            "weight": {
              "type": "number",
              "description": "Weight lifted, in kilograms. Must be greater than 0."
            },
            "reps": {
              "type": "integer",
              "description": "Repetitions completed with that weight. Must be an integer between 1 and 10."
            }
          },
          "required": ["weight", "reps"]
        }
        """;

    public LlmToolDto Definition { get; } = new(
        "estimate_one_rep_max",
        "Estimates the one-rep maximum (1RM) from a weight lifted and the repetitions completed using the Brzycki formula.",
        ParametersJsonSchema);

    public Task<ToolResultDto> ExecuteAsync(
        string argumentsJson,
        CancellationToken cancellationToken = default)
    {
        var (weight, repetitions) = ParseArguments(argumentsJson);
        var estimate = Math.Round(weight * 36m / (37m - repetitions), 2, MidpointRounding.AwayFromZero);

        var content = JsonSerializer.Serialize(new
        {
            Weight = weight,
            Repetitions = repetitions,
            EstimatedOneRepMax = estimate,
            Formula = FormulaName
        });

        return Task.FromResult(new ToolResultDto(content));
    }

    private static (decimal Weight, int Repetitions) ParseArguments(string argumentsJson)
    {
        if (string.IsNullOrWhiteSpace(argumentsJson))
        {
            throw new ArgumentException("Tool arguments cannot be empty.", nameof(argumentsJson));
        }

        try
        {
            using var document = JsonDocument.Parse(argumentsJson);

            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty("weight", out var weightElement) ||
                weightElement.ValueKind != JsonValueKind.Number ||
                !weightElement.TryGetDecimal(out var weight) ||
                weight <= 0)
            {
                throw new ArgumentException(
                    "Tool arguments must include a positive number 'weight'.",
                    nameof(argumentsJson));
            }

            if (!document.RootElement.TryGetProperty("reps", out var repsElement) ||
                repsElement.ValueKind != JsonValueKind.Number ||
                !repsElement.TryGetInt32(out var repetitions) ||
                repetitions < MinRepetitions ||
                repetitions > MaxRepetitions)
            {
                throw new ArgumentException(
                    $"Tool arguments must include an integer 'reps' between {MinRepetitions} and {MaxRepetitions}.",
                    nameof(argumentsJson));
            }

            return (weight, repetitions);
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
