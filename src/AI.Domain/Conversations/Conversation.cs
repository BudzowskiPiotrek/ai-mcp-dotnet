namespace AI.Domain.Conversations;

public sealed class Conversation
{
    public const int TitleMaxLength = 200;

    public Conversation(Guid id, string title, DateTimeOffset createdAt)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Conversation ID cannot be empty.", nameof(id));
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
        Title = normalizedTitle;
        CreatedAt = createdAt;
    }

    public Guid Id { get; }

    public string Title { get; }

    public DateTimeOffset CreatedAt { get; }
}
