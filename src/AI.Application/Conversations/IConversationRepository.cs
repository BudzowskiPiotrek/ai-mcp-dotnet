using AI.Domain.Conversations;

namespace AI.Application.Conversations;

public interface IConversationRepository
{
    Task AddAsync(Conversation conversation, CancellationToken cancellationToken = default);

    Task<Conversation?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
