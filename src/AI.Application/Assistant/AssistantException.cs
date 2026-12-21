namespace AI.Application.Assistant;

public enum AssistantFailure
{
    ToolNotAllowed,
    ToolExecutionFailed,
    MaxToolIterationsExceeded
}

public sealed class AssistantException : Exception
{
    public AssistantException(AssistantFailure failure, string message) : base(message)
    {
        Failure = failure;
    }

    public AssistantFailure Failure { get; }
}
