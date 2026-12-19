using AI.Domain.Conversations;
using AI.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace AI.Infrastructure.Persistence.Context;

public sealed class ConversationDbContext : DbContext
{
    public ConversationDbContext(DbContextOptions<ConversationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<Message> Messages => Set<Message>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new ConversationConfiguration());
        modelBuilder.ApplyConfiguration(new MessageConfiguration());
    }
}
