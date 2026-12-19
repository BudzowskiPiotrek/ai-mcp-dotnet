namespace AI.Application.Vectors;

public enum VectorStoreFailure
{
    InvalidInput,
    DimensionMismatch
}

public sealed class VectorStoreException : Exception
{
    public VectorStoreException(VectorStoreFailure failure, string message) : base(message)
    {
        Failure = failure;
    }

    public VectorStoreFailure Failure { get; }
}
