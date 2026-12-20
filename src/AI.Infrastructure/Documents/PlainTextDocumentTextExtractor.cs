using AI.Application.Documents;
using Microsoft.Extensions.Options;
using System.Text;

namespace AI.Infrastructure.Documents;

public sealed class PlainTextDocumentTextExtractor : IDocumentTextExtractor
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".txt",
            ".md"
        };

    private static readonly Encoding StrictUtf8 = new UTF8Encoding(
        encoderShouldEmitUTF8Identifier: false,
        throwOnInvalidBytes: true);

    private readonly DocumentExtractionOptions _options;

    public PlainTextDocumentTextExtractor(IOptions<DocumentExtractionOptions> options)
    {
        _options = options.Value;
    }

    public async Task<string> ExtractAsync(
        string fileName,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new DocumentIngestionException(
                DocumentIngestionFailure.InvalidInput,
                "File name is required.");
        }

        if (content is null)
        {
            throw new DocumentIngestionException(
                DocumentIngestionFailure.InvalidInput,
                "Document content is required.");
        }

        var extension = Path.GetExtension(fileName.Trim());

        if (!SupportedExtensions.Contains(extension))
        {
            throw new DocumentIngestionException(
                DocumentIngestionFailure.UnsupportedFormat,
                $"Unsupported document format '{extension}'.");
        }

        try
        {
            using var reader = new StreamReader(
                content,
                StrictUtf8,
                detectEncodingFromByteOrderMarks: true,
                bufferSize: 4096,
                leaveOpen: true);

            var builder = new StringBuilder();
            var buffer = new char[4096];
            int read;

            while ((read = await reader.ReadAsync(buffer.AsMemory(), cancellationToken)) > 0)
            {
                if (builder.Length + read > _options.MaxCharacters)
                {
                    throw new DocumentIngestionException(
                        DocumentIngestionFailure.InvalidInput,
                        $"The document exceeds the maximum of {_options.MaxCharacters} characters.");
                }

                builder.Append(buffer, 0, read);
            }

            return builder.ToString();
        }
        catch (DecoderFallbackException)
        {
            throw new DocumentIngestionException(
                DocumentIngestionFailure.ExtractionFailed,
                "The document is not valid UTF-8 text.");
        }
        catch (IOException)
        {
            throw new DocumentIngestionException(
                DocumentIngestionFailure.ExtractionFailed,
                "The document could not be read.");
        }
    }
}
