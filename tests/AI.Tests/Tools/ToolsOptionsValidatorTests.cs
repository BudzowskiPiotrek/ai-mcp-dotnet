using AI.Application.Tools;
using AI.Infrastructure.Tools;

namespace AI.Tests.Tools;

public class ToolsOptionsValidatorTests
{
    private readonly ToolsOptionsValidator _validator = new();

    [Fact]
    public void Validate_ValidOptions_Succeeds()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new ToolsOptions { Enabled = ["rag_search"] };

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_EmptyEnabledList_Succeeds()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new ToolsOptions();

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" rag_search")]
    [InlineData("rag_search ")]
    public void Validate_InvalidToolName_Fails(string toolName)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new ToolsOptions { Enabled = [toolName] };

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Failed);
    }

    [Fact]
    public void Validate_DuplicateToolNames_Fails()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new ToolsOptions { Enabled = ["rag_search", "rag_search"] };

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("duplicate"));
    }
}
