namespace AI.Application.Documents;

public interface IDocumentTextExtractor
{
    Task<string> ExtractAsync(string fileName, Stream content, CancellationToken cancellationToken = default);
}
