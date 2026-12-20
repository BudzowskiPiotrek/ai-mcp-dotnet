namespace AI.Application.Rag;

public sealed class RagOptions
{
    public const string SectionName = "Rag";

    public int TopK { get; set; } = 5;

    public double MinSimilarity { get; set; } = 0.30;

    public int MaxContextCharacters { get; set; } = 8000;
}
