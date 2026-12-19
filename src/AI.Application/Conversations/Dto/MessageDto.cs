using AI.Domain.Conversations;

namespace AI.Application.Conversations.Dto;

public sealed record MessageDto(
    Guid Id,
    MessageRole Role,
    string Content,
    DateTimeOffset CreatedAt)
{
    public static MessageDto FromDomain(Message message)
    {
        return new MessageDto(
            message.Id,
            message.Role,
            message.Content,
            message.CreatedAt);
    }
}
