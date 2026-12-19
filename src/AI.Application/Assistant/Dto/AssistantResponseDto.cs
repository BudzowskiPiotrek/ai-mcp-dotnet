namespace AI.Application.Assistant.Dto;

public sealed record AssistantResponseDto(
    Guid ConversationId,
    string Answer,
    DateTimeOffset CreatedAt);
