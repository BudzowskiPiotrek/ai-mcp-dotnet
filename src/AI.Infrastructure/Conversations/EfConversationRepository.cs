using AI.Application.Conversations;
using AI.Domain.Conversations;
using AI.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace AI.Infrastructure.Conversations;

public sealed class EfConversationRepository : IConversationRepository
{
    private const string ConversationIdProperty = "conversation_id";
    private const string SequenceProperty = "sequence";

    private readonly ConversationDbContext _dbContext;

    public EfConversationRepository(ConversationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(
        Conversation conversation,
        CancellationToken cancellationToken = default)
    {
        _dbContext.Conversations.Add(conversation);

        var sequence = 0;

        foreach (var message in conversation.Messages)
        {
            var entry = _dbContext.Entry(message);
            entry.Property(ConversationIdProperty).CurrentValue = conversation.Id;
            entry.Property(SequenceProperty).CurrentValue = sequence++;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Conversation?> FindByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Conversations
            .AsNoTracking()
            .Include(conversation => conversation.Messages
                .OrderBy(message => EF.Property<int>(message, SequenceProperty)))
            .SingleOrDefaultAsync(conversation => conversation.Id == id, cancellationToken);
    }

    public async Task UpdateAsync(
        Conversation conversation,
        CancellationToken cancellationToken = default)
    {
        var existing = await _dbContext.Conversations
            .Include(stored => stored.Messages
                .OrderBy(message => EF.Property<int>(message, SequenceProperty)))
            .SingleOrDefaultAsync(stored => stored.Id == conversation.Id, cancellationToken);

        if (existing is null)
        {
            await AddAsync(conversation, cancellationToken);
            return;
        }

        _dbContext.Entry(existing)
            .Property(nameof(Conversation.UpdatedAt))
            .CurrentValue = conversation.UpdatedAt;

        var existingMessageIds = existing.Messages
            .Select(message => message.Id)
            .ToHashSet();

        var nextSequence = existing.Messages.Count;
        var pendingMessages = conversation.Messages
            .Where(message => !existingMessageIds.Contains(message.Id))
            .ToArray();

        foreach (var message in pendingMessages)
        {
            _dbContext.Messages.Add(message);

            var entry = _dbContext.Entry(message);
            entry.Property(ConversationIdProperty).CurrentValue = existing.Id;
            entry.Property(SequenceProperty).CurrentValue = nextSequence++;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
