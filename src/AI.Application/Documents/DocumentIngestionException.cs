namespace AI.Application.Documents;

public enum DocumentIngestionFailure
{
    InvalidInput,
    UnsupportedFormat,
    ExtractionFailed,
    EmptyDocument,
    InvalidEmbedding
}

public sealed class DocumentIngestionException : Exception
{
    public DocumentIngestionException(DocumentIngestionFailure failure, string message) : base(message)
    {
        Failure = failure;
    }

    public DocumentIngestionFailure Failure { get; }
}
