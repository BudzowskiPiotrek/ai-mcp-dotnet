using AI.Application.Documents.Helpers;

namespace AI.Tests.Documents;

public class TextNormalizerTests
{
    [Fact]
    public void Normalize_CollapsesWhitespaceAndNormalizesLineEndings()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var input = "  Hola   mundo\r\n\r\n\r\n  Segunda\tlinea  ";

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = TextNormalizer.Normalize(input);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal("Hola mundo\n\nSegunda linea", result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   \r\n\t  ")]
    public void Normalize_EmptyOrWhitespace_ReturnsEmpty(string input)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = TextNormalizer.Normalize(input);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(string.Empty, result);
    }
}
