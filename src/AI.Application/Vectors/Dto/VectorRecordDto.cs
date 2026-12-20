namespace AI.Application.Vectors.Dto;

public sealed record VectorRecordDto(
    Guid Id,
    IReadOnlyList<float> Vector,
    IReadOnlyDictionary<string, string>? Metadata = null,
    string? Content = null);
