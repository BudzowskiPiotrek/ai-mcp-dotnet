namespace AI.Infrastructure.Embeddings;

public sealed class EmbeddingClientOptions
{
    public const string SectionName = "Embeddings";

    public string BaseUrl { get; set; } = "http://localhost:11434/v1/";

    public string Model { get; set; } = "bge-m3";

    public string ApiKey { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 30; // 1-300

    public int ExpectedDimensions { get; set; } = 1024; // 1-3072
}
