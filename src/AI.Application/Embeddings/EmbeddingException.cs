namespace AI.Application.Embeddings;

public enum EmbeddingFailure
{
    NotConfigured,
    InvalidInput,
    Timeout,
    ProviderError,
    InvalidResponse
}

public sealed class EmbeddingException : Exception
{
    public EmbeddingException(EmbeddingFailure failure, string message) : base(message)
    {
        Failure = failure;
    }

    public EmbeddingFailure Failure { get; }
}
