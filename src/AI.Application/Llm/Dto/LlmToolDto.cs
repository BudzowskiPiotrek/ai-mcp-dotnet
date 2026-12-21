namespace AI.Application.Llm.Dto;

public sealed record LlmToolDto(
    string Name,
    string Description,
    string ParametersJsonSchema);
