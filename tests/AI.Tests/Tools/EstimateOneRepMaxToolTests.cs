using AI.Application.Tools.Implementations;
using System.Globalization;
using System.Text.Json;

namespace AI.Tests.Tools;

public class EstimateOneRepMaxToolTests
{
    [Theory]
    [InlineData("""{"weight":100,"reps":5}""", "112.5")]
    [InlineData("""{"weight":80,"reps":8}""", "99.31")]
    [InlineData("""{"weight":60,"reps":1}""", "60")]
    [InlineData("""{"weight":72.5,"reps":3}""", "76.76")]
    public async Task ExecuteAsync_WithValidArguments_ReturnsBrzyckiEstimate(
        string argumentsJson,
        string expectedEstimate)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var tool = new EstimateOneRepMaxTool();

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await tool.ExecuteAsync(argumentsJson);

        //---------------------------------------------------------------------------------------------------------------- Assert
        using var content = JsonDocument.Parse(result.Content);
        var estimate = content.RootElement.GetProperty("EstimatedOneRepMax").GetDecimal();
        Assert.Equal(decimal.Parse(expectedEstimate, CultureInfo.InvariantCulture), estimate);
        Assert.Equal("Brzycki", content.RootElement.GetProperty("Formula").GetString());
    }

    [Theory]
    [InlineData("""{"weight":100,"reps":5}""", 100, 5)]
    [InlineData("""{"weight":82.5,"reps":10}""", 82.5, 10)]
    public async Task ExecuteAsync_WithValidArguments_EchoesInputs(
        string argumentsJson,
        decimal expectedWeight,
        int expectedRepetitions)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var tool = new EstimateOneRepMaxTool();

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await tool.ExecuteAsync(argumentsJson);

        //---------------------------------------------------------------------------------------------------------------- Assert
        using var content = JsonDocument.Parse(result.Content);
        Assert.Equal(expectedWeight, content.RootElement.GetProperty("Weight").GetDecimal());
        Assert.Equal(expectedRepetitions, content.RootElement.GetProperty("Repetitions").GetInt32());
    }

    [Fact]
    public void Definition_ExposesExpectedNameAndSchema()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var tool = new EstimateOneRepMaxTool();

        //---------------------------------------------------------------------------------------------------------------- Act and Assert
        Assert.Equal("estimate_one_rep_max", tool.Definition.Name);

        using var schema = JsonDocument.Parse(tool.Definition.ParametersJsonSchema);
        var required = schema.RootElement.GetProperty("required").EnumerateArray().Select(element => element.GetString() ?? string.Empty).ToArray();
        Assert.Equal(["weight", "reps"], required);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-json")]
    [InlineData("{}")]
    [InlineData("""{"weight":100}""")]
    [InlineData("""{"reps":5}""")]
    [InlineData("""{"weight":0,"reps":5}""")]
    [InlineData("""{"weight":-10,"reps":5}""")]
    [InlineData("""{"weight":"100","reps":5}""")]
    [InlineData("""{"weight":100,"reps":0}""")]
    [InlineData("""{"weight":100,"reps":11}""")]
    [InlineData("""{"weight":100,"reps":5.5}""")]
    [InlineData("""{"weight":100,"reps":"5"}""")]
    public async Task ExecuteAsync_WithInvalidArguments_ThrowsArgumentException(string argumentsJson)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var tool = new EstimateOneRepMaxTool();

        //---------------------------------------------------------------------------------------------------------------- Act and Assert
        await Assert.ThrowsAsync<ArgumentException>(() => tool.ExecuteAsync(argumentsJson));
    }
}
