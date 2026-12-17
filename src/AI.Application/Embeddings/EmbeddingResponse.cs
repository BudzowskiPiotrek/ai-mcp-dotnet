namespace AI.Application.Embeddings;

public sealed record EmbeddingResponse(IReadOnlyList<float> Vector);
