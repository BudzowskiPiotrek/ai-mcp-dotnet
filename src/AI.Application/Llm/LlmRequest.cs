namespace AI.Application.Llm;

public sealed record LlmRequest(string Prompt, string? SystemPrompt = null);
