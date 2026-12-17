namespace AI.Infrastructure.Embeddings;

public sealed class EmbeddingClientOptions
{
    public const string SectionName = "Embeddings";

    public string BaseUrl { get; set; } = "https://api.openai.com/v1/";

    public string Model { get; set; } = "text-embedding-3-small";

    public string ApiKey { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 30; // 1-300

    public int ExpectedDimensions { get; set; } = 1536; // 1-3072
}
