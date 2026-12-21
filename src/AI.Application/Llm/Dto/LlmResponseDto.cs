namespace AI.Application.Llm.Dto;

public sealed record LlmResponseDto(
    string? Content,
    IReadOnlyList<LlmToolUseDto>? ToolUses = null)
{
    public bool IsValid => !string.IsNullOrWhiteSpace(Content) || ToolUses is { Count: > 0 };
}
