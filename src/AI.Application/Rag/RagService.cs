using AI.Application.Documents;
using AI.Application.Embeddings;
using AI.Application.Embeddings.Dto;
using AI.Application.Llm;
using AI.Application.Llm.Dto;
using AI.Application.Rag.Dto;
using AI.Application.Vectors;
using AI.Application.Vectors.Dto;
using System.Globalization;
using System.Text;

namespace AI.Application.Rag;

public sealed class RagService
{
    #region Fields
    public const string NoContextAnswer = "No se dispone de documentación para responder a esta consulta.";

    public const int MaxQuestionLength = 8000;
    public const int MaxMetadataFilters = 20;

    private const string SystemPrompt =
        "You are a retrieval-augmented assistant. Answer only with the provided context. " +
        "If the context does not contain the answer, state that you do not have enough information. " +
        "Cite the used fragments using their [n] references.";

    private readonly IEmbeddingGenerator _embeddingGenerator;
    private readonly IVectorStore _vectorStore;
    private readonly ILlmClient _llmClient;
    private readonly RagOptions _options;
    #endregion

    #region Constructors
    public RagService(
        IEmbeddingGenerator embeddingGenerator,
        IVectorStore vectorStore,
        ILlmClient llmClient,
        RagOptions options)
    {
        _embeddingGenerator = embeddingGenerator;
        _vectorStore = vectorStore;
        _llmClient = llmClient;
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }
    #endregion

    #region Methods
    public async Task<RagRetrievalDto> RetrieveAsync(
        string question,
        IReadOnlyDictionary<string, string>? metadataFilters = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedQuestion = ValidateQuestion(question);
        var filters = CopyAndValidateFilters(metadataFilters);

        var sources = await RetrieveCoreAsync(normalizedQuestion, filters, cancellationToken);

        return new RagRetrievalDto(sources.Count > 0, sources);
    }

    public async Task<RagAnswerDto> QueryAsync(
        string question,
        IReadOnlyDictionary<string, string>? metadataFilters = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedQuestion = ValidateQuestion(question);
        var filters = CopyAndValidateFilters(metadataFilters);

        var sources = await RetrieveCoreAsync(normalizedQuestion, filters, cancellationToken);

        if (sources.Count == 0)
        {
            return new RagAnswerDto(NoContextAnswer, false, []);
        }

        var llmResponse = await _llmClient.CompleteAsync(
            new LlmRequestDto(
            [
                new LlmMessageDto(LlmRole.System, SystemPrompt),
                new LlmMessageDto(LlmRole.User, BuildPrompt(normalizedQuestion, sources))
            ]),
            cancellationToken);

        var answer = llmResponse?.Content;

        if (string.IsNullOrWhiteSpace(answer))
        {
            throw new LlmException(
                LlmFailure.InvalidResponse,
                "The LLM provider returned an empty response.");
        }

        return new RagAnswerDto(answer, true, sources);
    }
    #endregion

    #region Private Methods
    private async Task<List<RagSourceDto>> RetrieveCoreAsync(
        string normalizedQuestion,
        IReadOnlyDictionary<string, string>? filters,
        CancellationToken cancellationToken)
    {
        var queryEmbedding = await _embeddingGenerator.GenerateAsync(
            new EmbeddingRequestDto(normalizedQuestion),
            cancellationToken);

        if (queryEmbedding is null || queryEmbedding.Vector is null || queryEmbedding.Vector.Count == 0)
        {
            throw new EmbeddingException(
                EmbeddingFailure.InvalidResponse,
                "The embedding provider returned an empty vector.");
        }

        var searchResults = await _vectorStore.SearchAsync(
            new VectorSearchQueryDto(
                queryEmbedding.Vector,
                _options.TopK,
                filters),
            cancellationToken);

        return SelectSources(searchResults);
    }

    private List<RagSourceDto> SelectSources(
        IReadOnlyList<VectorSearchResultDto>? searchResults)
    {
        var candidates = (searchResults ?? [])
            .Where(result =>
                result is not null &&
                result.Similarity >= _options.MinSimilarity &&
                !string.IsNullOrWhiteSpace(result.Content))
            .OrderByDescending(result => result.Similarity);

        var sources = new List<RagSourceDto>();
        var contextLength = 0;

        foreach (var result in candidates)
        {
            var content = result.Content!;
            var blockLength = content.Length + $"[{sources.Count + 1}] ".Length;

            if (sources.Count > 0)
            {
                blockLength += 1;
            }

            if (contextLength + blockLength > _options.MaxContextCharacters)
            {
                break;
            }

            sources.Add(ToSource(result, content));
            contextLength += blockLength;
        }

        return sources;
    }

    private static string BuildPrompt(string question, IReadOnlyList<RagSourceDto> sources)
    {
        var context = new StringBuilder();

        for (var index = 0; index < sources.Count; index++)
        {
            if (index > 0)
            {
                context.AppendLine();
            }

            context.Append('[')
                   .Append(index + 1)
                   .Append("] ")
                   .AppendLine(sources[index].Content);
        }

        return $"""
            Question: {question}

            Context:
            {context}

            Answer the question using only the context. Cite the fragments you use as [n].
            """;
    }

    private static RagSourceDto ToSource(VectorSearchResultDto result, string content)
    {
        var metadata = result.Metadata ?? new Dictionary<string, string>();

        var documentId = TryGetGuid(metadata, DocumentIngestionService.DocumentIdMetadataKey);
        var fileName = TryGetValue(metadata, DocumentIngestionService.FileNameMetadataKey);
        var chunkIndex = TryGetInt32(metadata, DocumentIngestionService.ChunkIndexMetadataKey);

        return new RagSourceDto(
            result.Id,
            result.Similarity,
            documentId,
            fileName,
            chunkIndex,
            content);
    }
    #endregion

    #region Validation Helpers
    private static string ValidateQuestion(string question)
    {
        if (string.IsNullOrWhiteSpace(question))
        {
            throw new ArgumentException("Question cannot be empty.", nameof(question));
        }

        var normalizedQuestion = question.Trim();

        if (normalizedQuestion.Length > MaxQuestionLength)
        {
            throw new ArgumentException(
                $"Question cannot exceed {MaxQuestionLength} characters.",
                nameof(question));
        }

        return normalizedQuestion;
    }

    private static IReadOnlyDictionary<string, string>? CopyAndValidateFilters(
        IReadOnlyDictionary<string, string>? metadataFilters)
    {
        if (metadataFilters is null || metadataFilters.Count == 0)
        {
            return null;
        }

        if (metadataFilters.Count > MaxMetadataFilters)
        {
            throw new ArgumentException(
                $"No more than {MaxMetadataFilters} metadata filters are allowed.",
                nameof(metadataFilters));
        }

        var copy = new Dictionary<string, string>(metadataFilters.Count, StringComparer.Ordinal);

        foreach (var filter in metadataFilters)
        {
            if (string.IsNullOrWhiteSpace(filter.Key))
            {
                throw new ArgumentException(
                    "Metadata filter keys cannot be empty.",
                    nameof(metadataFilters));
            }

            if (string.IsNullOrWhiteSpace(filter.Value))
            {
                throw new ArgumentException(
                    "Metadata filter values cannot be empty.",
                    nameof(metadataFilters));
            }

            copy[filter.Key] = filter.Value;
        }

        return copy;
    }
    #endregion

    #region Metadata Helpers
    private static string? TryGetValue(
        IReadOnlyDictionary<string, string> metadata,
        string key)
    {
        return metadata.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : null;
    }

    private static Guid? TryGetGuid(
        IReadOnlyDictionary<string, string> metadata,
        string key)
    {
        return metadata.TryGetValue(key, out var value) &&
               Guid.TryParse(value, out var parsed)
            ? parsed
            : null;
    }

    private static int? TryGetInt32(
        IReadOnlyDictionary<string, string> metadata,
        string key)
    {
        return metadata.TryGetValue(key, out var value) &&
               int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }
    #endregion
}
