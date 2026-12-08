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
        CancellationToken cancellationToken = default)
    {
        var conversation = new Conversation(
            Guid.NewGuid(),
            title,
            DateTimeOffset.UtcNow);

        await _repository.AddAsync(conversation, cancellationToken);

        return ConversationDto.FromDomain(conversation);
    }

    public async Task<ConversationDto?> GetAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var conversation = await _repository.FindByIdAsync(id, cancellationToken);

        return conversation is null
            ? null
            : ConversationDto.FromDomain(conversation);
    }
}
