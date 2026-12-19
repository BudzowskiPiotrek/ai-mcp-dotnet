using AI.Application.Conversations.Dto;
using AI.Domain.Conversations;

namespace AI.Application.Conversations;

public sealed class ConversationService
{
    private readonly IConversationRepository _repository;

    public ConversationService(IConversationRepository repository)
    {
        _repository = repository;
    }

    public async Task<ConversationDto> CreateAsync(
        string title,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var conversation = new Conversation(
            Guid.NewGuid(),
            userId,
            title,
            DateTimeOffset.UtcNow);

        await _repository.AddAsync(conversation, cancellationToken);

        return ConversationDto.FromDomain(conversation);
    }

    public async Task<ConversationDto?> GetAsync(
        Guid id,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var conversation = await FindOwnedAsync(id, userId, cancellationToken);

        return conversation is null
            ? null
            : ConversationDto.FromDomain(conversation);
    }

    public async Task<MessageDto?> AddMessageAsync(
        Guid id,
        string userId,
        MessageRole role,
        string content,
        CancellationToken cancellationToken = default)
    {
        var conversation = await FindOwnedAsync(id, userId, cancellationToken);

        if (conversation is null)
        {
            return null;
        }

        var message = conversation.AddMessage(
            role,
            content,
            DateTimeOffset.UtcNow);

        await _repository.UpdateAsync(conversation, cancellationToken);

        return MessageDto.FromDomain(message);
    }

    public async Task<IReadOnlyList<MessageDto>?> GetMessagesAsync(
        Guid id,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var conversation = await FindOwnedAsync(id, userId, cancellationToken);

        return conversation?.Messages
            .Select(MessageDto.FromDomain)
            .ToArray();
    }

    private async Task<Conversation?> FindOwnedAsync(
        Guid id,
        string userId,
        CancellationToken cancellationToken)
    {
        var conversation = await _repository.FindByIdAsync(id, cancellationToken);

        return conversation is not null &&
               string.Equals(conversation.UserId, userId, StringComparison.Ordinal)
            ? conversation
            : null;
    }
}