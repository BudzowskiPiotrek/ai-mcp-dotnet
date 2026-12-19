using AI.Application.Vectors.Dto;
using AI.Application.Vectors;
using AI.Infrastructure.Persistence.Context;
using AI.Infrastructure.Vectors;
using Microsoft.EntityFrameworkCore;

namespace AI.Tests.Vectors;

public class PostgresVectorStoreValidationTests
{
    private static ConversationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ConversationDbContext>()
            .UseNpgsql("Host=localhost;Database=unused")
            .Options;

        return new ConversationDbContext(options);
    }

    private static float[] UnitVector(int axis)
    {
        var vector = new float[PostgresVectorStore.Dimensions];
        vector[axis] = 1f;
        return vector;
    }

    [Fact]
    public async Task UpsertAsync_WithWrongDimensions_ThrowsDimensionMismatch()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var context = CreateContext();
        var store = new PostgresVectorStore(context);
        var record = new VectorRecordDto(Guid.NewGuid(), [1f, 0f]);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<VectorStoreException>(() => store.UpsertAsync(record));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(VectorStoreFailure.DimensionMismatch, exception.Failure);
    }

    [Fact]
    public async Task UpsertAsync_WithEmptyVector_ThrowsInvalidInput()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var context = CreateContext();
        var store = new PostgresVectorStore(context);
        var record = new VectorRecordDto(Guid.NewGuid(), []);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<VectorStoreException>(() => store.UpsertAsync(record));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(VectorStoreFailure.InvalidInput, exception.Failure);
    }

    [Fact]
    public async Task UpsertAsync_WithNonFiniteValue_ThrowsInvalidInput()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var context = CreateContext();
        var store = new PostgresVectorStore(context);
        var vector = UnitVector(0);
        vector[0] = float.NaN;
        var record = new VectorRecordDto(Guid.NewGuid(), vector);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<VectorStoreException>(() => store.UpsertAsync(record));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(VectorStoreFailure.InvalidInput, exception.Failure);
    }

    [Fact]
    public async Task UpsertAsync_WithEmptyMetadataKey_ThrowsInvalidInput()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var context = CreateContext();
        var store = new PostgresVectorStore(context);
        var record = new VectorRecordDto(
            Guid.NewGuid(),
            UnitVector(0),
            new Dictionary<string, string> { [""] = "value" });

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<VectorStoreException>(() => store.UpsertAsync(record));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(VectorStoreFailure.InvalidInput, exception.Failure);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task SearchAsync_WithLimitOutOfRange_ThrowsInvalidInput(int limit)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var context = CreateContext();
        var store = new PostgresVectorStore(context);
        var query = new VectorSearchQueryDto(UnitVector(0), limit);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<VectorStoreException>(() => store.SearchAsync(query));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(VectorStoreFailure.InvalidInput, exception.Failure);
    }

    [Fact]
    public async Task SearchAsync_WithWrongDimensions_ThrowsDimensionMismatch()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var context = CreateContext();
        var store = new PostgresVectorStore(context);
        var query = new VectorSearchQueryDto([1f, 0f, 0f]);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<VectorStoreException>(() => store.SearchAsync(query));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(VectorStoreFailure.DimensionMismatch, exception.Failure);
    }

    [Fact]
    public async Task SearchAsync_WithEmptyFilterKey_ThrowsInvalidInput()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var context = CreateContext();
        var store = new PostgresVectorStore(context);
        var query = new VectorSearchQueryDto(
            UnitVector(0),
            MetadataFilters: new Dictionary<string, string> { [" "] = "value" });

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<VectorStoreException>(() => store.SearchAsync(query));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(VectorStoreFailure.InvalidInput, exception.Failure);
    }
}
