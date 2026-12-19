namespace AI.Application.Vectors;

public sealed record VectorSearchQuery(
    IReadOnlyList<float> Vector,
    int Limit = 10,
    IReadOnlyDictionary<string, string>? MetadataFilters = null);
