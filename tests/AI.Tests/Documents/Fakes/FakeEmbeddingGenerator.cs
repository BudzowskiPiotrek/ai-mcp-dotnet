using AI.Application.Embeddings;
using AI.Application.Embeddings.Dto;

namespace AI.Tests.Documents.Fakes;

public sealed class FakeEmbeddingGenerator : IEmbeddingGenerator
{
    private readonly Func<string, IReadOnlyList<float>> _vectorFactory;

    public FakeEmbeddingGenerator(Func<string, IReadOnlyList<float>>? vectorFactory = null)
    {
        _vectorFactory = vectorFactory ?? (text => [text.Length, 1f]);
    }

    public List<string> Inputs { get; } = [];

    public Task<EmbeddingResponseDto> GenerateAsync(
        EmbeddingRequestDto request,
        CancellationToken cancellationToken = default)
    {
        Inputs.Add(request.Input);

        return Task.FromResult(new EmbeddingResponseDto(_vectorFactory(request.Input)));
    }
}
