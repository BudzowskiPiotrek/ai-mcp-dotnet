using AI.Application.Conversations;
using AI.Domain.Conversations;
using System.Collections.Concurrent;

namespace AI.Infrastructure.Conversations;

public sealed class InMemoryConversationRepository : IConversationRepository
{
    private readonly ConcurrentDictionary<Guid, Conversation> _conversations = new();

    public Task AddAsync(
        Conversation conversation,
        CancellationToken cancellationToken = default)
    {
        _conversations[conversation.Id] = conversation;

        return Task.CompletedTask;
    }

    public Task<Conversation?> FindByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _conversations.TryGetValue(id, out var conversation);

        return Task.FromResult(conversation);
    }

    public Task UpdateAsync(
        Conversation conversation,
        CancellationToken cancellationToken = default)
    {
        _conversations[conversation.Id] = conversation;

        return Task.CompletedTask;
    }
}