using AI.Application.Vectors.Dto;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using AI.Application.Vectors;
using AI.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace AI.Infrastructure.Vectors;

public sealed class PostgresVectorStore : IVectorStore
{
    public const int Dimensions = 1024;
    public const int MinLimit = 1;
    public const int MaxLimit = 100;

    private static readonly IReadOnlyDictionary<string, string> EmptyMetadata =
        new Dictionary<string, string>();

    private const string UpsertSql = """
        INSERT INTO vectors (id, embedding, metadata, content, created_at)
        VALUES (@id, CAST(@embedding AS vector), CAST(@metadata AS jsonb), @content, @created_at)
        ON CONFLICT (id) DO UPDATE
        SET embedding = EXCLUDED.embedding,
            metadata = EXCLUDED.metadata,
            content = EXCLUDED.content,
            created_at = EXCLUDED.created_at;
        """;

    private const string SearchSql = """
        SELECT id,
               1 - (embedding <=> CAST(@embedding AS vector)) AS similarity,
               metadata::text,
               content
        FROM vectors
        """;

    private readonly ConversationDbContext _dbContext;

    public PostgresVectorStore(ConversationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task UpsertAsync(
        VectorRecordDto record,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);
        ValidateVector(record.Vector);
        ValidateMetadata(record.Metadata);

        var connection = _dbContext.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;

        if (shouldClose)
        {
            await _dbContext.Database.OpenConnectionAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = UpsertSql;
            AddParameter(command, "@id", record.Id);
            AddParameter(command, "@embedding", FormatVector(record.Vector));
            AddParameter(command, "@metadata", SerializeMetadata(record.Metadata));
            AddParameter(command, "@content", record.Content is null ? DBNull.Value : record.Content);
            AddParameter(command, "@created_at", DateTimeOffset.UtcNow);

            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        finally
        {
            if (shouldClose)
            {
                await _dbContext.Database.CloseConnectionAsync();
            }
        }
    }

    public async Task<IReadOnlyList<VectorSearchResultDto>> SearchAsync(
        VectorSearchQueryDto query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ValidateVector(query.Vector);
        ValidateMetadata(query.MetadataFilters);

        if (query.Limit is < MinLimit or > MaxLimit)
        {
            throw new VectorStoreException(
                VectorStoreFailure.InvalidInput,
                $"Limit must be between {MinLimit} and {MaxLimit}.");
        }

        var connection = _dbContext.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;

        if (shouldClose)
        {
            await _dbContext.Database.OpenConnectionAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            var hasFilters = query.MetadataFilters is { Count: > 0 };

            command.CommandText = hasFilters
                ? $"{SearchSql}\nWHERE metadata @> CAST(@filters AS jsonb)\nORDER BY embedding <=> CAST(@embedding AS vector)\nLIMIT @limit;"
                : $"{SearchSql}\nORDER BY embedding <=> CAST(@embedding AS vector)\nLIMIT @limit;";

            AddParameter(command, "@embedding", FormatVector(query.Vector));
            AddParameter(command, "@limit", query.Limit);

            if (hasFilters)
            {
                AddParameter(command, "@filters", SerializeMetadata(query.MetadataFilters));
            }

            var results = new List<VectorSearchResultDto>(query.Limit);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                var metadata = JsonSerializer.Deserialize<Dictionary<string, string>>(reader.GetString(2))
                               ?? new Dictionary<string, string>();
                var content = reader.IsDBNull(3) ? null : reader.GetString(3);

                results.Add(new VectorSearchResultDto(
                    reader.GetGuid(0),
                    reader.GetDouble(1),
                    metadata,
                    content));
            }

            return results;
        }
        finally
        {
            if (shouldClose)
            {
                await _dbContext.Database.CloseConnectionAsync();
            }
        }
    }

    private static void ValidateVector(IReadOnlyList<float>? vector)
    {
        if (vector is null || vector.Count == 0)
        {
            throw new VectorStoreException(
                VectorStoreFailure.InvalidInput,
                "Vector is required.");
        }

        if (vector.Count != Dimensions)
        {
            throw new VectorStoreException(
                VectorStoreFailure.DimensionMismatch,
                $"Vector must have {Dimensions} dimensions.");
        }

        if (vector.Any(value => !float.IsFinite(value)))
        {
            throw new VectorStoreException(
                VectorStoreFailure.InvalidInput,
                "Vector values must be finite.");
        }
    }

    private static void ValidateMetadata(IReadOnlyDictionary<string, string>? metadata)
    {
        if (metadata is null)
        {
            return;
        }

        foreach (var entry in metadata)
        {
            if (string.IsNullOrWhiteSpace(entry.Key) || entry.Value is null)
            {
                throw new VectorStoreException(
                    VectorStoreFailure.InvalidInput,
                    "Metadata keys must be non-empty and values must not be null.");
            }
        }
    }

    private static string FormatVector(IReadOnlyList<float> vector)
    {
        var values = vector.Select(value => value.ToString("R", CultureInfo.InvariantCulture));

        return $"[{string.Join(",", values)}]";
    }

    private static string SerializeMetadata(IReadOnlyDictionary<string, string>? metadata)
    {
        return JsonSerializer.Serialize(metadata ?? EmptyMetadata);
    }

    private static void AddParameter(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
