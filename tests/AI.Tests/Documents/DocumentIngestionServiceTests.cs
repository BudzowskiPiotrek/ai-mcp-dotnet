using AI.Application.Documents;
using AI.Application.Documents.Dto;
using AI.Application.Embeddings;
using AI.Application.Vectors.Dto;
using AI.Infrastructure.Documents;
using AI.Tests.Documents.Fakes;
using Microsoft.Extensions.Options;
using System.Text;

namespace AI.Tests.Documents;

public class DocumentIngestionServiceTests
{
    private readonly Guid _documentId = Guid.NewGuid();

    private static DocumentIngestionService CreateService(
        string text,
        out FakeEmbeddingGenerator embeddings,
        out InMemoryVectorStore store,
        out StubDocumentTextExtractor extractor,
        Func<string, IReadOnlyList<float>>? vectorFactory = null)
    {
        embeddings = new FakeEmbeddingGenerator(vectorFactory);
        store = new InMemoryVectorStore();
        extractor = new StubDocumentTextExtractor(_ => text);

        return new DocumentIngestionService(extractor, embeddings, store);
    }

    private static IngestDocumentRequestDto CreateRequest(
        Guid documentId,
        string text,
        IReadOnlyDictionary<string, string>? metadata = null,
        int chunkSize = 50,
        int overlap = 10)
    {
        return new IngestDocumentRequestDto(
            documentId,
            "generic.txt",
            new MemoryStream(Encoding.UTF8.GetBytes(text)),
            metadata,
            chunkSize,
            overlap);
    }

    [Fact]
    public async Task IngestAsync_StoresChunksWithEmbeddingsAndMetadata()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var text = string.Join(' ', Enumerable.Repeat("palabra", 40));
        var metadata = new Dictionary<string, string>
        {
            ["source"] = "generic-manual",
            ["category"] = "operations"
        };
        var service = CreateService(text, out var embeddings, out var store, out _);

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await service.IngestAsync(CreateRequest(_documentId, text, metadata));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(_documentId, result.DocumentId);
        Assert.Equal("generic.txt", result.FileName);
        Assert.True(result.ChunkCount > 1);
        Assert.Equal(result.ChunkCount, result.Chunks.Count);
        Assert.Equal(result.ChunkCount, embeddings.Inputs.Count);
        Assert.Equal(result.ChunkCount, store.Records.Count);

        for (var index = 0; index < result.Chunks.Count; index++)
        {
            var chunk = result.Chunks[index];
            var record = Assert.Single(store.Records, item => item.Id == chunk.Id);

            Assert.Equal(index, chunk.Index);
            Assert.Equal(chunk.Text.Length, chunk.Length);
            Assert.Equal(embeddings.Inputs[index], chunk.Text);
            Assert.Equal(chunk.Text, record.Content);
            Assert.Equal(chunk.Id, DocumentIngestionService.CreateChunkId(_documentId, index));
            Assert.Equal(_documentId.ToString("D"), record.Metadata![DocumentIngestionService.DocumentIdMetadataKey]);
            Assert.Equal("generic.txt", record.Metadata[DocumentIngestionService.FileNameMetadataKey]);
            Assert.Equal(index.ToString(), record.Metadata[DocumentIngestionService.ChunkIndexMetadataKey]);
            Assert.Equal(result.ChunkCount.ToString(), record.Metadata[DocumentIngestionService.ChunkCountMetadataKey]);
            Assert.Equal("generic-manual", record.Metadata["source"]);
            Assert.Equal("operations", record.Metadata["category"]);
        }
    }

    [Fact]
    public async Task IngestAsync_SameDocumentTwice_ReusesChunkIds()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var text = "Contenido estable para reingesta.";
        var service = CreateService(text, out _, out var store, out _);

        //---------------------------------------------------------------------------------------------------------------- Act
        var first = await service.IngestAsync(CreateRequest(_documentId, text));
        var second = await service.IngestAsync(CreateRequest(_documentId, text));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(first.Chunks.Select(chunk => chunk.Id), second.Chunks.Select(chunk => chunk.Id));
        Assert.Equal(second.ChunkCount, store.Records.Count);
    }

    [Fact]
    public async Task IngestAsync_WhenEmbeddingFails_DoesNotStoreChunks()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var text = string.Join(' ', Enumerable.Repeat("palabra", 40));
        var calls = 0;
        var service = CreateService(
            text,
            out _,
            out var store,
            out _,
            _ =>
            {
                calls++;

                if (calls == 2)
                {
                    throw new EmbeddingException(EmbeddingFailure.ProviderError, "Provider failed.");
                }

                return [1f, 0f];
            });

        //---------------------------------------------------------------------------------------------------------------- Act and Assert
        await Assert.ThrowsAsync<EmbeddingException>(
            () => service.IngestAsync(CreateRequest(_documentId, text)));

        Assert.Empty(store.Records);
    }

    [Fact]
    public async Task IngestAsync_WhenEmbeddingIsEmpty_ThrowsInvalidEmbedding()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var service = CreateService("texto", out _, out var store, out _, _ => []);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<DocumentIngestionException>(
            () => service.IngestAsync(CreateRequest(_documentId, "texto")));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(DocumentIngestionFailure.InvalidEmbedding, exception.Failure);
        Assert.Empty(store.Records);
    }

    [Fact]
    public async Task IngestAsync_WhitespaceDocument_ThrowsEmptyDocument()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var service = CreateService("  \r\n\t  ", out var embeddings, out var store, out _);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<DocumentIngestionException>(
            () => service.IngestAsync(CreateRequest(_documentId, "  \r\n\t  ")));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(DocumentIngestionFailure.EmptyDocument, exception.Failure);
        Assert.Empty(embeddings.Inputs);
        Assert.Empty(store.Records);
    }

    [Fact]
    public async Task IngestAsync_ReservedMetadataKey_ThrowsInvalidInputBeforeExtraction()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var service = CreateService("texto", out _, out _, out var extractor);
        var metadata = new Dictionary<string, string>
        {
            ["documentId"] = "override"
        };

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<DocumentIngestionException>(
            () => service.IngestAsync(CreateRequest(_documentId, "texto", metadata)));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(DocumentIngestionFailure.InvalidInput, exception.Failure);
        Assert.Equal(0, extractor.Calls);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(10, -1)]
    [InlineData(10, 10)]
    public async Task IngestAsync_InvalidChunkOptions_ThrowsInvalidInput(int chunkSize, int overlap)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var service = CreateService("texto", out _, out _, out var extractor);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<DocumentIngestionException>(
            () => service.IngestAsync(CreateRequest(_documentId, "texto", chunkSize: chunkSize, overlap: overlap)));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(DocumentIngestionFailure.InvalidInput, exception.Failure);
        Assert.Equal(0, extractor.Calls);
    }

    [Fact]
    public async Task IngestAsync_EmptyDocumentId_ThrowsInvalidInput()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var service = CreateService("texto", out _, out _, out _);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<DocumentIngestionException>(
            () => service.IngestAsync(CreateRequest(Guid.Empty, "texto")));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(DocumentIngestionFailure.InvalidInput, exception.Failure);
    }

    [Fact]
    public async Task IngestAsync_ChunksCanBeRetrievedBySimilarityWithFilters()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var text =
            new string('x', 60) +
            " manzana roja " +
            new string('y', 60) +
            " platano amarillo " +
            new string('z', 60);
        var service = CreateService(
            text,
            out _,
            out var store,
            out _,
            input => input.Contains("manzana", StringComparison.Ordinal) ? [1f, 0f] : [0f, 1f]);

        //---------------------------------------------------------------------------------------------------------------- Act
        await service.IngestAsync(CreateRequest(_documentId, text, chunkSize: 60, overlap: 10));
        var results = await store.SearchAsync(new VectorSearchQueryDto(
            [1f, 0f],
            Limit: 1,
            MetadataFilters: new Dictionary<string, string>
            {
                [DocumentIngestionService.DocumentIdMetadataKey] = _documentId.ToString("D")
            }));

        //---------------------------------------------------------------------------------------------------------------- Assert
        var best = Assert.Single(results);
        var record = Assert.Single(store.Records, item => item.Id == best.Id);

        Assert.Equal(1f, record.Vector[0]);
        Assert.Equal(0f, record.Vector[1]);
        Assert.Equal(_documentId.ToString("D"), best.Metadata[DocumentIngestionService.DocumentIdMetadataKey]);
    }

    [Fact]
    public async Task IngestAsync_FixtureDocument_EndToEndWithRealExtractor()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var extractor = new PlainTextDocumentTextExtractor(
            Options.Create(new DocumentExtractionOptions { MaxCharacters = 10_000 }));
        var embeddings = new FakeEmbeddingGenerator();
        var store = new InMemoryVectorStore();
        var service = new DocumentIngestionService(extractor, embeddings, store);
        var fixturePath = Path.Combine(
            AppContext.BaseDirectory,
            "Documents",
            "Fixtures",
            "generic-guide.txt");
        await using var content = File.OpenRead(fixturePath);
        var request = new IngestDocumentRequestDto(
            _documentId,
            "generic-guide.txt",
            content,
            new Dictionary<string, string> { ["source"] = "fixture" },
            ChunkSize: 80,
            Overlap: 10);

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await service.IngestAsync(request);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.ChunkCount > 1);
        Assert.Equal(result.ChunkCount, store.Records.Count);
        Assert.All(result.Chunks, chunk =>
            Assert.False(string.IsNullOrWhiteSpace(chunk.Text)));
        Assert.All(store.Records, record =>
        {
            Assert.Equal(_documentId.ToString("D"), record.Metadata![DocumentIngestionService.DocumentIdMetadataKey]);
            Assert.Equal("generic-guide.txt", record.Metadata[DocumentIngestionService.FileNameMetadataKey]);
            Assert.Equal("fixture", record.Metadata["source"]);
        });
    }
}
