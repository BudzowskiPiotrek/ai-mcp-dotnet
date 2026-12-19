using AI.Application.Embeddings.Dto;

namespace AI.Application.Embeddings;

public interface IEmbeddingGenerator
{
    Task<EmbeddingResponseDto> GenerateAsync(EmbeddingRequestDto request, CancellationToken cancellationToken = default);
}
