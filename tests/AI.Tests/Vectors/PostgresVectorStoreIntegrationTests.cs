using AI.Application.Vectors.Dto;
using AI.Application.Vectors;
using AI.Infrastructure.Persistence.Context;
using AI.Infrastructure.Vectors;
using Microsoft.EntityFrameworkCore;

namespace AI.Tests.Vectors;

public sealed class PostgresFactAttribute : FactAttribute
{
    public const string ConnectionStringVariable = "AI_TEST_POSTGRES";

    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionStringVariable)))
        {
            Skip = $"Set {ConnectionStringVariable} to a disposable PostgreSQL database with pgvector to run this test.";
        }
    }
}

public class PostgresVectorStoreIntegrationTests
{
    private static readonly SemaphoreSlim MigrationLock = new(1, 1);
    private static bool _migrated;

    private static async Task<ConversationDbContext> CreateMigratedContextAsync()
    {
        var connectionString = Environment.GetEnvironmentVariable(PostgresFactAttribute.ConnectionStringVariable)
                               ?? throw new InvalidOperationException("PostgreSQL test connection string is missing.");

        var context = new ConversationDbContext(
            new DbContextOptionsBuilder<ConversationDbContext>()
                .UseNpgsql(connectionString)
                .Options);

        await MigrationLock.WaitAsync();

        try
        {
            if (!_migrated)
            {
                await context.Database.MigrateAsync();
                _migrated = true;
            }
        }
        finally
        {
            MigrationLock.Release();
        }

        await context.Database.ExecuteSqlRawAsync("DELETE FROM vectors;");

        return context;
    }

    private static float[] UnitVector(int axis)
    {
        var vector = new float[PostgresVectorStore.Dimensions];
        vector[axis] = 1f;
        return vector;
    }

    private static float[] MixedVector(int firstAxis, float firstValue, int secondAxis, float secondValue)
    {
        var vector = UnitVector(firstAxis);
        vector[firstAxis] = firstValue;
        vector[secondAxis] = secondValue;
        return vector;
    }

    private static async Task<PostgresVectorStore> CreateStoreAsync()
    {
        var context = await CreateMigratedContextAsync();
        return new PostgresVectorStore(context);
    }

    [PostgresFact]
    public async Task SearchAsync_OrdersBySimilarityAndRespectsLimit()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var store = await CreateStoreAsync();
        var nearestId = Guid.NewGuid();
        var middleId = Guid.NewGuid();
        var farthestId = Guid.NewGuid();

        await store.UpsertAsync(new VectorRecordDto(nearestId, UnitVector(0), new Dictionary<string, string> { ["label"] = "nearest" }));
        await store.UpsertAsync(new VectorRecordDto(middleId, MixedVector(0, 0.8f, 1, 0.6f), new Dictionary<string, string> { ["label"] = "middle" }));
        await store.UpsertAsync(new VectorRecordDto(farthestId, UnitVector(1), new Dictionary<string, string> { ["label"] = "farthest" }));

        //---------------------------------------------------------------------------------------------------------------- Act
        var results = await store.SearchAsync(new VectorSearchQueryDto(UnitVector(0), Limit: 3));
        var limited = await store.SearchAsync(new VectorSearchQueryDto(UnitVector(0), Limit: 1));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(new[] { nearestId, middleId, farthestId }, results.Select(result => result.Id));
        Assert.InRange(results[0].Similarity, 0.9999, 1.0001);
        Assert.InRange(results[1].Similarity, 0.7999, 0.8001);
        Assert.InRange(results[2].Similarity, -0.0001, 0.0001);
        Assert.Equal("nearest", results[0].Metadata["label"]);
        Assert.Equal("middle", results[1].Metadata["label"]);
        Assert.Equal("farthest", results[2].Metadata["label"]);

        var single = Assert.Single(limited);
        Assert.Equal(nearestId, single.Id);
    }

    [PostgresFact]
    public async Task UpsertAsync_WithExistingId_UpdatesVectorAndMetadata()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var store = await CreateStoreAsync();
        var id = Guid.NewGuid();

        await store.UpsertAsync(new VectorRecordDto(
            id,
            UnitVector(0),
            new Dictionary<string, string> { ["kind"] = "old", ["version"] = "1" }));

        //---------------------------------------------------------------------------------------------------------------- Act
        await store.UpsertAsync(new VectorRecordDto(
            id,
            UnitVector(1),
            new Dictionary<string, string> { ["kind"] = "new", ["version"] = "2" }));

        var results = await store.SearchAsync(new VectorSearchQueryDto(UnitVector(1)));
        var oldFilterResults = await store.SearchAsync(new VectorSearchQueryDto(
            UnitVector(1),
            MetadataFilters: new Dictionary<string, string> { ["kind"] = "old" }));

        //---------------------------------------------------------------------------------------------------------------- Assert
        var result = Assert.Single(results);
        Assert.Equal(id, result.Id);
        Assert.InRange(result.Similarity, 0.9999, 1.0001);
        Assert.Equal("new", result.Metadata["kind"]);
        Assert.Equal("2", result.Metadata["version"]);
        Assert.Equal(2, result.Metadata.Count);
        Assert.Empty(oldFilterResults);
    }

    [PostgresFact]
    public async Task SearchAsync_WithMetadataFilters_ReturnsOnlyMatchingRecords()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var store = await CreateStoreAsync();
        var alphaDocumentId = Guid.NewGuid();
        var betaDocumentId = Guid.NewGuid();
        var alphaNoteId = Guid.NewGuid();

        await store.UpsertAsync(new VectorRecordDto(
            alphaDocumentId,
            UnitVector(0),
            new Dictionary<string, string> { ["tenant"] = "alpha", ["kind"] = "doc" }));
        await store.UpsertAsync(new VectorRecordDto(
            betaDocumentId,
            UnitVector(1),
            new Dictionary<string, string> { ["tenant"] = "beta", ["kind"] = "doc" }));
        await store.UpsertAsync(new VectorRecordDto(
            alphaNoteId,
            MixedVector(0, 0.6f, 1, 0.8f),
            new Dictionary<string, string> { ["tenant"] = "alpha", ["kind"] = "note" }));

        //---------------------------------------------------------------------------------------------------------------- Act
        var all = await store.SearchAsync(new VectorSearchQueryDto(UnitVector(0)));
        var byTenant = await store.SearchAsync(new VectorSearchQueryDto(
            UnitVector(0),
            MetadataFilters: new Dictionary<string, string> { ["tenant"] = "alpha" }));
        var byTenantAndKind = await store.SearchAsync(new VectorSearchQueryDto(
            UnitVector(0),
            MetadataFilters: new Dictionary<string, string> { ["tenant"] = "alpha", ["kind"] = "doc" }));
        var noMatch = await store.SearchAsync(new VectorSearchQueryDto(
            UnitVector(0),
            MetadataFilters: new Dictionary<string, string> { ["tenant"] = "gamma" }));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(3, all.Count);
        Assert.Equal(new[] { alphaDocumentId, alphaNoteId }, byTenant.Select(result => result.Id));
        var onlyDocument = Assert.Single(byTenantAndKind);
        Assert.Equal(alphaDocumentId, onlyDocument.Id);
        Assert.InRange(onlyDocument.Similarity, 0.9999, 1.0001);
        Assert.Equal("alpha", onlyDocument.Metadata["tenant"]);
        Assert.Equal("doc", onlyDocument.Metadata["kind"]);
        Assert.Empty(noMatch);
    }
}
