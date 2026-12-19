using AI.Domain.Conversations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AI.Infrastructure.Persistence.Configurations;

public sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("conversations");

        builder.HasKey(conversation => conversation.Id);
        builder.Property(conversation => conversation.Id)
               .HasColumnName("id")
               .ValueGeneratedNever();

        builder.Property(conversation => conversation.UserId)
               .HasColumnName("user_id")
               .HasMaxLength(Conversation.UserIdMaxLength)
               .IsRequired();

        builder.Property(conversation => conversation.Title)
               .HasColumnName("title")
               .HasMaxLength(Conversation.TitleMaxLength)
               .IsRequired();

        builder.Property(conversation => conversation.CreatedAt)
               .HasColumnName("created_at")
               .IsRequired();

        builder.Property(conversation => conversation.UpdatedAt)
               .HasColumnName("updated_at")
               .IsRequired();

        builder.HasIndex(conversation => conversation.UserId)
               .HasDatabaseName("ix_conversations_user_id");

        builder.HasMany(conversation => conversation.Messages)
               .WithOne()
               .HasForeignKey("conversation_id")
               .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(conversation => conversation.Messages)
               .HasField("_messages")
               .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
