using AI.Domain.Conversations;

namespace AI.Application.Conversations.Dto;

public sealed record ConversationDto(
    Guid Id,
    string Title,
    DateTimeOffset CreatedAt)
{
    public static ConversationDto FromDomain(Conversation conversation)
    {
        return new ConversationDto(
            conversation.Id,
            conversation.Title,
            conversation.CreatedAt);
    }
}