using AI.Application.Documents.Dto;
using AI.Application.Documents.Helpers;
using AI.Application.Embeddings;
using AI.Application.Embeddings.Dto;
using AI.Application.Vectors;
using AI.Application.Vectors.Dto;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AI.Application.Documents;

public sealed class DocumentIngestionService
{
    public const string DocumentIdMetadataKey = "documentId";
    public const string FileNameMetadataKey = "fileName";
    public const string ChunkIndexMetadataKey = "chunkIndex";
    public const string ChunkCountMetadataKey = "chunkCount";

    private static readonly string[] ReservedMetadataKeys =
    [
        DocumentIdMetadataKey,
        FileNameMetadataKey,
        ChunkIndexMetadataKey,
        ChunkCountMetadataKey
    ];

    private readonly IDocumentTextExtractor _textExtractor;
    private readonly IEmbeddingGenerator _embeddingGenerator;
    private readonly IVectorStore _vectorStore;

    public DocumentIngestionService(
        IDocumentTextExtractor textExtractor,
        IEmbeddingGenerator embeddingGenerator,
        IVectorStore vectorStore)
    {
        _textExtractor = textExtractor;
        _embeddingGenerator = embeddingGenerator;
        _vectorStore = vectorStore;
    }

    public async Task<IngestDocumentResultDto> IngestAsync(
        IngestDocumentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateRequest(request);

        var metadata = CopyAndValidateMetadata(request.Metadata);

        var extractedText = await _textExtractor.ExtractAsync(
            request.FileName,
            request.Content,
            cancellationToken);

        var normalizedText = TextNormalizer.Normalize(extractedText);

        if (normalizedText.Length == 0)
        {
            throw new DocumentIngestionException(
                DocumentIngestionFailure.EmptyDocument,
                "The document does not contain text to ingest.");
        }

        IReadOnlyList<string> chunkTexts;

        try
        {
            chunkTexts = TextChunker.Split(normalizedText, request.ChunkSize, request.Overlap);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            throw new DocumentIngestionException(DocumentIngestionFailure.InvalidInput, exception.Message);
        }

        if (chunkTexts.Count == 0)
        {
            throw new DocumentIngestionException(
                DocumentIngestionFailure.EmptyDocument,
                "The document does not contain text to ingest.");
        }

        var chunks = new List<DocumentChunkDto>(chunkTexts.Count);
        var records = new List<VectorRecordDto>(chunkTexts.Count);

        for (var index = 0; index < chunkTexts.Count; index++)
        {
            var text = chunkTexts[index];
            var embedding = await _embeddingGenerator.GenerateAsync(
                new EmbeddingRequestDto(text),
                cancellationToken);

            if (embedding is null || embedding.Vector is null || embedding.Vector.Count == 0)
            {
                throw new DocumentIngestionException(
                    DocumentIngestionFailure.InvalidEmbedding,
                    "The embedding provider returned an empty vector.");
            }

            var id = CreateChunkId(request.DocumentId, index);
            var chunkMetadata = BuildChunkMetadata(
                metadata,
                request.DocumentId,
                request.FileName,
                index,
                chunkTexts.Count);

            records.Add(new VectorRecordDto(id, embedding.Vector, chunkMetadata, text));
            chunks.Add(new DocumentChunkDto(id, index, text, text.Length));
        }

        foreach (var record in records)
        {
            await _vectorStore.UpsertAsync(record, cancellationToken);
        }

        return new IngestDocumentResultDto(
            request.DocumentId,
            request.FileName,
            chunks.Count,
            chunks);
    }

    public static Guid CreateChunkId(Guid documentId, int chunkIndex)
    {
        if (documentId == Guid.Empty)
        {
            throw new DocumentIngestionException(
                DocumentIngestionFailure.InvalidInput,
                "Document ID is required.");
        }

        if (chunkIndex < 0)
        {
            throw new DocumentIngestionException(
                DocumentIngestionFailure.InvalidInput,
                "Chunk index cannot be negative.");
        }

        var input = $"{documentId:N}:{chunkIndex.ToString(CultureInfo.InvariantCulture)}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));

        return new Guid(hash.AsSpan(0, 16));
    }

    private static void ValidateRequest(IngestDocumentRequestDto request)
    {
        if (request.DocumentId == Guid.Empty)
        {
            throw new DocumentIngestionException(
                DocumentIngestionFailure.InvalidInput,
                "Document ID is required.");
        }

        if (string.IsNullOrWhiteSpace(request.FileName))
        {
            throw new DocumentIngestionException(
                DocumentIngestionFailure.InvalidInput,
                "File name is required.");
        }

        if (request.Content is null)
        {
            throw new DocumentIngestionException(
                DocumentIngestionFailure.InvalidInput,
                "Document content is required.");
        }

        if (request.ChunkSize <= 0)
        {
            throw new DocumentIngestionException(
                DocumentIngestionFailure.InvalidInput,
                "Chunk size must be greater than zero.");
        }

        if (request.Overlap < 0 || request.Overlap >= request.ChunkSize)
        {
            throw new DocumentIngestionException(
                DocumentIngestionFailure.InvalidInput,
                "Chunk overlap must be greater than or equal to zero and less than chunk size.");
        }
    }

    private static IReadOnlyDictionary<string, string> CopyAndValidateMetadata(
        IReadOnlyDictionary<string, string>? metadata)
    {
        if (metadata is null || metadata.Count == 0)
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }

        var copy = new Dictionary<string, string>(metadata.Count, StringComparer.Ordinal);

        foreach (var pair in metadata)
        {
            if (string.IsNullOrWhiteSpace(pair.Key))
            {
                throw new DocumentIngestionException(
                    DocumentIngestionFailure.InvalidInput,
                    "Metadata keys cannot be empty.");
            }

            if (pair.Value is null)
            {
                throw new DocumentIngestionException(
                    DocumentIngestionFailure.InvalidInput,
                    "Metadata values cannot be null.");
            }

            if (ReservedMetadataKeys.Any(key =>
                    string.Equals(key, pair.Key, StringComparison.OrdinalIgnoreCase)))
            {
                throw new DocumentIngestionException(
                    DocumentIngestionFailure.InvalidInput,
                    $"Metadata key '{pair.Key}' is reserved.");
            }

            copy[pair.Key] = pair.Value;
        }

        return copy;
    }

    private static IReadOnlyDictionary<string, string> BuildChunkMetadata(
        IReadOnlyDictionary<string, string> metadata,
        Guid documentId,
        string fileName,
        int chunkIndex,
        int chunkCount)
    {
        var result = metadata.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

        result[DocumentIdMetadataKey] = documentId.ToString("D");
        result[FileNameMetadataKey] = fileName.Trim();
        result[ChunkIndexMetadataKey] = chunkIndex.ToString(CultureInfo.InvariantCulture);
        result[ChunkCountMetadataKey] = chunkCount.ToString(CultureInfo.InvariantCulture);

        return result;
    }
}
