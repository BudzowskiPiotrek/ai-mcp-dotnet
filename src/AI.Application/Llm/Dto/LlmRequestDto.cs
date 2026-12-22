namespace AI.Application.Llm.Dto;

public sealed record LlmRequestDto(
    IReadOnlyList<LlmMessageDto> Messages,
    IReadOnlyList<LlmToolDto>? Tools = null);
