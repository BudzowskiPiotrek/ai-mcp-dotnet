using AI.Application.Vectors.Dto;

namespace AI.Application.Vectors;

public interface IVectorStore
{
    Task UpsertAsync(VectorRecordDto record, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VectorSearchResultDto>> SearchAsync(VectorSearchQueryDto query, CancellationToken cancellationToken = default);
}
