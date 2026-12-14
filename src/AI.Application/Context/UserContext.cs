namespace AI.Application.Context;

public sealed record UserContext
{
    public const int MaxUserIdLength = 200;

    private UserContext(string userId)
    {
        UserId = userId;
    }

    public string UserId { get; }

    public static UserContext? TryCreate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var userId = value.Trim();

        if (userId.Length > MaxUserIdLength || userId.Any(char.IsControl))
        {
            return null;
        }

        return new UserContext(userId);
    }
}
