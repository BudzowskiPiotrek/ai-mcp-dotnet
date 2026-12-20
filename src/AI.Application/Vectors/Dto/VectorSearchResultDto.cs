namespace AI.Application.Vectors.Dto;

public sealed record VectorSearchResultDto(
    Guid Id,
    double Similarity,
    IReadOnlyDictionary<string, string> Metadata,
    string? Content = null);
