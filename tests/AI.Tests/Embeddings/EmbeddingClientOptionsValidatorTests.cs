using AI.Infrastructure.Embeddings;

namespace AI.Tests.Embeddings;

public class EmbeddingClientOptionsValidatorTests
{
    private readonly EmbeddingClientOptionsValidator _validator = new();

    [Fact]
    public void Validate_DefaultOptions_Succeeds()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new EmbeddingClientOptions();

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_InvalidBaseUrl_Fails()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new EmbeddingClientOptions { BaseUrl = "not-a-url" };

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("BaseUrl"));
    }

    [Fact]
    public void Validate_EmptyModel_Fails()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new EmbeddingClientOptions { Model = "   " };

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("Model"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(301)]
    public void Validate_TimeoutOutOfRange_Fails(int timeoutSeconds)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new EmbeddingClientOptions { TimeoutSeconds = timeoutSeconds };

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("TimeoutSeconds"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3073)]
    public void Validate_ExpectedDimensionsOutOfRange_Fails(int expectedDimensions)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new EmbeddingClientOptions { ExpectedDimensions = expectedDimensions };

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("ExpectedDimensions"));
    }
}
