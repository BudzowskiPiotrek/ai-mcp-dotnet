namespace AI.Application.Assistant;

public sealed record AssistantResponse(
    Guid ConversationId,
    string Answer,
    DateTimeOffset CreatedAt);
