using AI.Infrastructure.Llm;

namespace AI.Tests.Llm;

public class OpenAiLlmOptionsValidatorTests
{
    private readonly OpenAiLlmOptionsValidator _validator = new();

    [Fact]
    public void Validate_DefaultOptions_Succeeds()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new OpenAiLlmOptions();

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(301)]
    public void Validate_TimeoutOutOfRange_Fails(int timeoutSeconds)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new OpenAiLlmOptions { TimeoutSeconds = timeoutSeconds };

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("TimeoutSeconds"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100_001)]
    public void Validate_MaxOutputTokensOutOfRange_Fails(int maxOutputTokens)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new OpenAiLlmOptions { MaxOutputTokens = maxOutputTokens };

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("MaxOutputTokens"));
    }

    [Fact]
    public void Validate_InvalidBaseUrl_Fails()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new OpenAiLlmOptions { BaseUrl = "not-a-url" };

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
        var options = new OpenAiLlmOptions { Model = "   " };

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("Model"));
    }
}
