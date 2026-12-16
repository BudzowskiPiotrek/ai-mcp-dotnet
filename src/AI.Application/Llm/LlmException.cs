namespace AI.Application.Llm;

public enum LlmFailure
{
    NotConfigured,
    Timeout,
    ProviderError,
    InvalidResponse
}

public sealed class LlmException : Exception
{
    public LlmException(LlmFailure failure, string message) : base(message)
    {
        Failure = failure;
    }

    public LlmFailure Failure { get; }
}
