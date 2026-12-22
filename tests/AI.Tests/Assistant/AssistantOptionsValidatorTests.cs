using AI.Application.Assistant;
using AI.Infrastructure.Assistant;

namespace AI.Tests.Assistant;

public class AssistantOptionsValidatorTests
{
    private readonly AssistantOptionsValidator _validator = new();

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(20)]
    public void Validate_ValidMaxToolIterations_Succeeds(int maxToolIterations)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new AssistantOptions
        {
            MaxToolIterations = maxToolIterations
        };

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(21)]
    public void Validate_MaxToolIterationsOutOfRange_Fails(int maxToolIterations)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var options = new AssistantOptions
        {
            MaxToolIterations = maxToolIterations
        };

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = _validator.Validate(null, options);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("MaxToolIterations"));
    }
}
