namespace AI.Application.Vectors;

public sealed record VectorSearchResult(
    Guid Id,
    double Similarity,
    IReadOnlyDictionary<string, string> Metadata);
