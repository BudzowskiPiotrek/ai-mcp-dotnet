using AI.Application.Vectors;
using AI.Application.Vectors.Dto;
using System.Collections.Concurrent;

namespace AI.Tests.Documents.Fakes;

public sealed class InMemoryVectorStore : IVectorStore
{
    private readonly ConcurrentDictionary<Guid, VectorRecordDto> _records = new();

    public IReadOnlyCollection<VectorRecordDto> Records => _records.Values.ToArray();

    public Task UpsertAsync(
        VectorRecordDto record,
        CancellationToken cancellationToken = default)
    {
        _records[record.Id] = record;

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<VectorSearchResultDto>> SearchAsync(
        VectorSearchQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var results = _records.Values
            .Where(record => Matches(record.Metadata, query.MetadataFilters))
            .Select(record => new VectorSearchResultDto(
                record.Id,
                Cosine(query.Vector, record.Vector),
                record.Metadata ?? new Dictionary<string, string>(),
                record.Content))
            .OrderByDescending(result => result.Similarity)
            .Take(query.Limit)
            .ToArray();

        return Task.FromResult<IReadOnlyList<VectorSearchResultDto>>(results);
    }

    private static bool Matches(
        IReadOnlyDictionary<string, string>? metadata,
        IReadOnlyDictionary<string, string>? filters)
    {
        if (filters is null || filters.Count == 0)
        {
            return true;
        }

        if (metadata is null)
        {
            return false;
        }

        return filters.All(filter =>
            metadata.TryGetValue(filter.Key, out var value) &&
            string.Equals(value, filter.Value, StringComparison.Ordinal));
    }

    private static double Cosine(IReadOnlyList<float> left, IReadOnlyList<float> right)
    {
        if (left.Count == 0 || left.Count != right.Count)
        {
            return 0;
        }

        double dot = 0;
        double leftNorm = 0;
        double rightNorm = 0;

        for (var index = 0; index < left.Count; index++)
        {
            dot += left[index] * right[index];
            leftNorm += left[index] * left[index];
            rightNorm += right[index] * right[index];
        }

        var denominator = Math.Sqrt(leftNorm) * Math.Sqrt(rightNorm);

        return denominator == 0 ? 0 : dot / denominator;
    }
}
