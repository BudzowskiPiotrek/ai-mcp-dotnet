namespace AI.Application.Embeddings;

public interface IEmbeddingGenerator
{
    Task<EmbeddingResponse> GenerateAsync(
        EmbeddingRequest request,
        CancellationToken cancellationToken = default);
}
