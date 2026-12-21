namespace AI.Application.Llm.Dto;

public sealed record LlmMessageDto(
    LlmRole Role,
    string? Content = null,
    IReadOnlyList<LlmToolUseDto>? ToolUses = null,
    string? ToolCallId = null,
    string? ToolName = null);
