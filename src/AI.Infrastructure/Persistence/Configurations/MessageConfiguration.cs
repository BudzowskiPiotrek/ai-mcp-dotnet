using AI.Domain.Conversations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AI.Infrastructure.Persistence.Configurations;

public sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable("messages");

        builder.HasKey(message => message.Id);
        builder.Property(message => message.Id)
               .HasColumnName("id")
               .ValueGeneratedNever();

        builder.Property(message => message.Role)
               .HasColumnName("role")
               .HasConversion<string>()
               .HasMaxLength(20)
               .IsRequired();

        builder.Property(message => message.Content)
               .HasColumnName("content")
               .HasMaxLength(Message.ContentMaxLength)
               .IsRequired();

        builder.Property(message => message.CreatedAt)
               .HasColumnName("created_at")
               .IsRequired();

        builder.Property<Guid>("conversation_id")
               .HasColumnName("conversation_id")
               .IsRequired();

        builder.Property<int>("sequence")
               .HasColumnName("sequence")
               .IsRequired();

        builder.HasIndex("conversation_id", "sequence")
               .IsUnique()
               .HasDatabaseName("ux_messages_conversation_id_sequence");
    }
}
