using AI.Infrastructure.Rag;
using AI.Application.Rag;

namespace AI.Tests.Rag;

public class RagOptionsValidatorTests
{
    private readonly RagOptionsValidator _validator = new();

    [Fact]
    public void Validate_ValidOptions_Succeeds()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new RagOptions
        {
            TopK = 5,
            MinSimilarity = 0.3,
            MaxContextCharacters = 8000
        };

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(0, 0.3, 8000)]
    [InlineData(21, 0.3, 8000)]
    [InlineData(5, -0.1, 8000)]
    [InlineData(5, 1.1, 8000)]
    [InlineData(5, 0.3, 0)]
    [InlineData(5, 0.3, 50_001)]
    public void Validate_OutOfRangeOptions_Fails(
        int topK,
        double minSimilarity,
        int maxContextCharacters)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new RagOptions
        {
            TopK = topK,
            MinSimilarity = minSimilarity,
            MaxContextCharacters = maxContextCharacters
        };

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Failed);
    }
}
