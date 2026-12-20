namespace AI.Infrastructure.Documents;

public sealed class DocumentExtractionOptions
{
    public const string SectionName = "Ingestion";

    public int MaxCharacters { get; set; } = 1_000_000; // 1-10000000
}
