using AI.Infrastructure.Documents;

namespace AI.Tests.Documents;

public class DocumentExtractionOptionsValidatorTests
{
    private readonly DocumentExtractionOptionsValidator _validator = new();

    [Fact]
    public void Validate_ValidOptions_Succeeds()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new DocumentExtractionOptions { MaxCharacters = 1000 };

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10_000_001)]
    public void Validate_OutOfRangeOptions_Fails(int maxCharacters)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new DocumentExtractionOptions { MaxCharacters = maxCharacters };

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Failed);
    }
}
