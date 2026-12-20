using AI.Application.Documents.Helpers;

namespace AI.Tests.Documents;

public class TextChunkerTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(10, -1)]
    [InlineData(10, 10)]
    public void Split_InvalidOptions_ThrowsArgumentOutOfRange(int chunkSize, int overlap)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange

        //---------------------------------------------------------------------------------------------------------------- Act and Assert
        Assert.Throws<ArgumentOutOfRangeException>(
            () => TextChunker.Split("contenido", chunkSize, overlap));
    }

    [Fact]
    public void Split_EmptyText_ReturnsNoChunks()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange

        //---------------------------------------------------------------------------------------------------------------- Act
        var chunks = TextChunker.Split("   ", 10, 2);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Empty(chunks);
    }

    [Fact]
    public void Split_UsesOverlapAndCoversFullText()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var text = "abcdefghij";

        //---------------------------------------------------------------------------------------------------------------- Act
        var chunks = TextChunker.Split(text, 5, 2);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(["abcde", "defgh", "ghij"], chunks);
    }

    [Fact]
    public void Split_PrefersWhitespaceBoundariesAndRespectsMaxSize()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var text = "alpha beta gamma delta epsilon zeta eta theta iota kappa lambda";

        //---------------------------------------------------------------------------------------------------------------- Act
        var chunks = TextChunker.Split(text, 20, 5);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.NotEmpty(chunks);
        Assert.All(chunks, chunk =>
        {
            Assert.InRange(chunk.Length, 1, 20);
            Assert.Contains(chunk, text);
        });
        Assert.StartsWith("alpha", chunks[0]);
        Assert.EndsWith("lambda", chunks[^1]);
    }
}
