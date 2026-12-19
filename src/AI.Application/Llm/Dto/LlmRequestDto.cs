namespace AI.Application.Llm.Dto;

public sealed record LlmRequestDto(string Prompt, string? SystemPrompt = null);
