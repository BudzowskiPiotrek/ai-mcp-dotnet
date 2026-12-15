namespace AI.Domain.Conversations;

public sealed class Conversation
{
    public const int TitleMaxLength = 200;
    public const int UserIdMaxLength = 200;

    private readonly List<Message> _messages = [];

    public Conversation(
        Guid id,
        string userId,
        string title,
        DateTimeOffset createdAt)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Conversation ID cannot be empty.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("Conversation user ID cannot be empty.", nameof(userId));
        }

        var normalizedUserId = userId.Trim();

        if (normalizedUserId.Length > UserIdMaxLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(userId),
                $"Conversation user ID cannot exceed {UserIdMaxLength} characters.");
        }

        if (normalizedUserId.Any(char.IsControl))
        {
            throw new ArgumentException(
                "Conversation user ID cannot contain control characters.",
                nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Conversation title cannot be empty.", nameof(title));
        }

        var normalizedTitle = title.Trim();

        if (normalizedTitle.Length > TitleMaxLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(title),
                $"Conversation title cannot exceed {TitleMaxLength} characters.");
        }

        Id = id;
        UserId = normalizedUserId;
        Title = normalizedTitle;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; }

    public string UserId { get; }

    public string Title { get; }

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyList<Message> Messages => _messages;

    public Message AddMessage(
        MessageRole role,
        string content,
        DateTimeOffset createdAt)
    {
        var message = new Message(Guid.NewGuid(), role, content, createdAt);

        _messages.Add(message);
        UpdatedAt = createdAt;

        return message;
    }
}
