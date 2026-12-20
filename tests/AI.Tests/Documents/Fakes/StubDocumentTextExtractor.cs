using AI.Application.Documents;
using AI.Application.Embeddings;
using AI.Application.Embeddings.Dto;
using AI.Application.Vectors;
using AI.Application.Vectors.Dto;
using System.Collections.Concurrent;

namespace AI.Tests.Documents;

public sealed class StubDocumentTextExtractor : IDocumentTextExtractor
{
    private readonly Func<string, string> _textFactory;

    public StubDocumentTextExtractor(Func<string, string> textFactory)
    {
        _textFactory = textFactory;
    }

    public int Calls { get; private set; }

    public string? LastFileName { get; private set; }

    public Task<string> ExtractAsync(
        string fileName,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        Calls++;
        LastFileName = fileName;

        return Task.FromResult(_textFactory(fileName));
    }
}
