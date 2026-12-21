using AI.Application.Documents;
using AI.Application.Llm.Dto;
using AI.Application.Rag;
using AI.Application.Vectors.Dto;
using AI.Tests.Documents.Fakes;
using AI.Tests.Llm;

namespace AI.Tests.Rag;

public class RagServiceTests
{
    [Fact]
    public async Task QueryAsync_WithRelevantChunks_ReturnsAnswerAndSources()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var embeddings = new FakeEmbeddingGenerator(_ => [1f, 0f]);
        var store = new InMemoryVectorStore();
        var llm = new FakeLlmClient();
        var service = new RagService(embeddings, store, llm, new RagOptions());

        var documentId = Guid.NewGuid();
        var otherDocumentId = Guid.NewGuid();
        var chunkId = Guid.NewGuid();

        await store.UpsertAsync(new VectorRecordDto(chunkId, [1f, 0f], CreateMetadata(documentId, 0), "Contenido relevante."));
        await store.UpsertAsync(new VectorRecordDto(Guid.NewGuid(), [0f, 1f], CreateMetadata(documentId, 1), "Contenido irrelevante."));
        await store.UpsertAsync(new VectorRecordDto(Guid.NewGuid(), [1f, 0f], CreateMetadata(otherDocumentId, 0), "Contenido de otro documento."));

        var filters = new Dictionary<string, string>
        {
            [DocumentIngestionService.DocumentIdMetadataKey] = documentId.ToString("D")
        };

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await service.QueryAsync("  ¿Qué dice el manual?  ", filters);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal("¿Qué dice el manual?", Assert.Single(embeddings.Inputs));
        Assert.True(result.HasContext);
        Assert.StartsWith("Response to:", result.Answer);

        var source = Assert.Single(result.Sources);
        Assert.Equal(chunkId, source.ChunkId);
        Assert.Equal(documentId, source.DocumentId);
        Assert.Equal("manual.md", source.FileName);
        Assert.Equal(0, source.ChunkIndex);
        Assert.Equal(1d, source.Similarity, 3);
        Assert.Equal("Contenido relevante.", source.Content);

        var request = Assert.IsType<LlmRequestDto>(llm.LastRequest);

        Assert.Collection(
            request.Messages,
            message =>
            {
                Assert.Equal(LlmRole.System, message.Role);
                Assert.False(string.IsNullOrWhiteSpace(message.Content));
            },
            message =>
            {
                Assert.Equal(LlmRole.User, message.Role);

                var content = message.Content ?? string.Empty;

                Assert.Contains("[1] Contenido relevante.", content);
                Assert.DoesNotContain("Contenido irrelevante.", content);
                Assert.DoesNotContain("Contenido de otro documento.", content);
            });
        Assert.Null(request.Tools);
    }

    [Fact]
    public async Task QueryAsync_WithoutRelevantChunks_ReturnsControlledAnswerWithoutCallingLlm()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var embeddings = new FakeEmbeddingGenerator(_ => [1f, 0f]);
        var llm = new FakeLlmClient();
        var service = new RagService(embeddings, new InMemoryVectorStore(), llm, new RagOptions());

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await service.QueryAsync("Consulta sin documentación");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(RagService.NoContextAnswer, result.Answer);
        Assert.False(result.HasContext);
        Assert.Empty(result.Sources);
        Assert.Equal("Consulta sin documentación", Assert.Single(embeddings.Inputs));
        Assert.Null(llm.LastRequest);
    }

    private static IReadOnlyDictionary<string, string> CreateMetadata(Guid documentId, int chunkIndex)
    {
        return new Dictionary<string, string>
        {
            [DocumentIngestionService.DocumentIdMetadataKey] = documentId.ToString("D"),
            [DocumentIngestionService.FileNameMetadataKey] = "manual.md",
            [DocumentIngestionService.ChunkIndexMetadataKey] = chunkIndex.ToString(),
            [DocumentIngestionService.ChunkCountMetadataKey] = "2"
        };
    }
}
