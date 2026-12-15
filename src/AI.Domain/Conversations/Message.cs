namespace AI.Domain.Conversations;

public sealed class Message
{
    public const int ContentMaxLength = 8000;

    public Message(Guid id, MessageRole role, string content, DateTimeOffset createdAt)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Message ID cannot be empty.", nameof(id));
        }

        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role), "Message role is invalid.");
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("Message content cannot be empty.", nameof(content));
        }

        var normalizedContent = content.Trim();

        if (normalizedContent.Length > ContentMaxLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(content),
                $"Message content cannot exceed {ContentMaxLength} characters.");
        }

        Id = id;
        Role = role;
        Content = normalizedContent;
        CreatedAt = createdAt;
    }

    public Guid Id { get; }

    public MessageRole Role { get; }

    public string Content { get; }

    public DateTimeOffset CreatedAt { get; }
}
