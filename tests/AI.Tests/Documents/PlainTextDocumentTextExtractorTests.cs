using AI.Application.Documents;
using AI.Infrastructure.Documents;
using Microsoft.Extensions.Options;
using System.Text;

namespace AI.Tests.Documents;

public class PlainTextDocumentTextExtractorTests
{
    private static PlainTextDocumentTextExtractor CreateExtractor(int maxCharacters = 1_000_000)
    {
        return new PlainTextDocumentTextExtractor(
            Options.Create(new DocumentExtractionOptions { MaxCharacters = maxCharacters }));
    }

    [Fact]
    public async Task ExtractAsync_TextFile_ReadsContentAndKeepsStreamOpen()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var extractor = CreateExtractor();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("Hola\r\nmundo"));

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await extractor.ExtractAsync("notes.txt", stream);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal("Hola\r\nmundo", result);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public async Task ExtractAsync_MarkdownWithBom_ReadsContent()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var extractor = CreateExtractor();
        var bytes = Encoding.UTF8.GetPreamble()
            .Concat(Encoding.UTF8.GetBytes("# Título"))
            .ToArray();
        using var stream = new MemoryStream(bytes);

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await extractor.ExtractAsync("guide.md", stream);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal("# Título", result);
    }

    [Fact]
    public async Task ExtractAsync_UnsupportedExtension_ThrowsUnsupportedFormat()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var extractor = CreateExtractor();
        using var stream = new MemoryStream([1, 2, 3]);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<DocumentIngestionException>(
            () => extractor.ExtractAsync("document.pdf", stream));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(DocumentIngestionFailure.UnsupportedFormat, exception.Failure);
    }

    [Fact]
    public async Task ExtractAsync_EmptyFileName_ThrowsInvalidInput()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var extractor = CreateExtractor();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("texto"));

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<DocumentIngestionException>(
            () => extractor.ExtractAsync("   ", stream));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(DocumentIngestionFailure.InvalidInput, exception.Failure);
    }

    [Fact]
    public async Task ExtractAsync_InvalidUtf8_ThrowsExtractionFailed()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var extractor = CreateExtractor();
        using var stream = new MemoryStream([0xC3, 0x28]);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<DocumentIngestionException>(
            () => extractor.ExtractAsync("broken.txt", stream));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(DocumentIngestionFailure.ExtractionFailed, exception.Failure);
    }

    [Fact]
    public async Task ExtractAsync_ExceedsMaxCharacters_ThrowsInvalidInput()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var extractor = CreateExtractor(maxCharacters: 5);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("123456"));

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Assert.ThrowsAsync<DocumentIngestionException>(
            () => extractor.ExtractAsync("long.txt", stream));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(DocumentIngestionFailure.InvalidInput, exception.Failure);
    }
}
