namespace AI.Application.Vectors.Dto;

public sealed record VectorSearchQueryDto(
    IReadOnlyList<float> Vector,
    int Limit = 10,
    IReadOnlyDictionary<string, string>? MetadataFilters = null);
