using AI.Application.Documents;
using AI.Application.Rag;
using AI.Application.Tools.Implementations;
using AI.Application.Vectors.Dto;
using AI.Tests.Documents.Fakes;
using AI.Tests.Llm;
using System.Text.Json;

namespace AI.Tests.Tools;

public class RagSearchToolTests
{
    [Fact]
    public async Task ExecuteAsync_WithRelevantChunk_ReturnsSourcesWithoutCallingLlm()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var embeddings = new FakeEmbeddingGenerator(_ => [1f, 0f]);
        var store = new InMemoryVectorStore();
        var llm = new FakeLlmClient();
        var rag = new RagService(embeddings, store, llm, new RagOptions());
        var tool = new RagSearchTool(rag);
        var documentId = Guid.NewGuid();
        var chunkId = Guid.NewGuid();

        await store.UpsertAsync(new VectorRecordDto(chunkId, [1f, 0f], CreateMetadata(documentId), "Contenido relevante."));

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await tool.ExecuteAsync("""{"query":"manual"}""");

        //---------------------------------------------------------------------------------------------------------------- Assert
        var source = Assert.Single(result.Sources!);
        Assert.Equal(chunkId, source.ChunkId);
        Assert.Equal("Contenido relevante.", source.Content);
        Assert.Equal("manual", Assert.Single(embeddings.Inputs));
        Assert.Null(llm.LastRequest);

        using var content = JsonDocument.Parse(result.Content);
        Assert.True(content.RootElement.GetProperty("HasContext").GetBoolean());
        Assert.Equal(1, content.RootElement.GetProperty("Sources").GetArrayLength());
    }

    [Fact]
    public async Task ExecuteAsync_WithoutRelevantChunks_ReturnsEmptySourcesWithoutCallingLlm()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var embeddings = new FakeEmbeddingGenerator(_ => [1f, 0f]);
        var llm = new FakeLlmClient();
        var rag = new RagService(embeddings, new InMemoryVectorStore(), llm, new RagOptions());
        var tool = new RagSearchTool(rag);

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await tool.ExecuteAsync("""{"query":"manual"}""");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Empty(result.Sources!);
        Assert.Null(llm.LastRequest);

        using var content = JsonDocument.Parse(result.Content);
        Assert.False(content.RootElement.GetProperty("HasContext").GetBoolean());
        Assert.Equal(0, content.RootElement.GetProperty("Sources").GetArrayLength());
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-json")]
    [InlineData("{}")]
    [InlineData("{\"query\":\"   \"}")]
    [InlineData("{\"query\":123}")]
    public async Task ExecuteAsync_WithInvalidArguments_ThrowsArgumentException(string argumentsJson)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var rag = new RagService(new FakeEmbeddingGenerator(_ => [1f, 0f]), new InMemoryVectorStore(), new FakeLlmClient(), new RagOptions());
        var tool = new RagSearchTool(rag);

        //---------------------------------------------------------------------------------------------------------------- Act and Assert
        await Assert.ThrowsAsync<ArgumentException>(() => tool.ExecuteAsync(argumentsJson));
    }

    private static IReadOnlyDictionary<string, string> CreateMetadata(Guid documentId)
    {
        return new Dictionary<string, string>
        {
            [DocumentIngestionService.DocumentIdMetadataKey] = documentId.ToString("D"),
            [DocumentIngestionService.FileNameMetadataKey] = "manual.md",
            [DocumentIngestionService.ChunkIndexMetadataKey] = "0",
            [DocumentIngestionService.ChunkCountMetadataKey] = "1"
        };
    }
}
