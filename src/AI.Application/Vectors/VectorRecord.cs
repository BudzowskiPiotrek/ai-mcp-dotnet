namespace AI.Application.Vectors;

public sealed record VectorRecord(
    Guid Id,
    IReadOnlyList<float> Vector,
    IReadOnlyDictionary<string, string>? Metadata = null);
