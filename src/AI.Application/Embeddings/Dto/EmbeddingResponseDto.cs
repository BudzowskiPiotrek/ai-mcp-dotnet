namespace AI.Application.Embeddings.Dto;

public sealed record EmbeddingResponseDto(IReadOnlyList<float> Vector);
