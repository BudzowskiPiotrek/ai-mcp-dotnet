namespace AI.Application.Llm.Dto;

public sealed record LlmToolUseDto(
    string Id,
    string Name,
    string ArgumentsJson,
    string? ThoughtSignature = null);
