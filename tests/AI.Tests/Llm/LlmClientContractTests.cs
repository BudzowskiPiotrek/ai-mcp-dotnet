using AI.Application.Llm;
using AI.Application.Llm.Dto;

namespace AI.Tests.Llm;

public class LlmClientContractTests
{
    [Fact]
    public async Task CompleteAsync_ReturnsResponseAndCapturesMessagesAndTools()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        ILlmClient client = new FakeLlmClient();
        var tool = new LlmToolDto(
            "text_statistics",
            "Counts words and characters.",
            """{"type":"object","properties":{"text":{"type":"string"}}}""");
        var request = new LlmRequestDto(
            [
                new LlmMessageDto(LlmRole.System, "Answer in English"),
                new LlmMessageDto(LlmRole.User, "Hello")
            ],
            [tool]);

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.CompleteAsync(request);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal("Response to: Hello", response.Content);
        Assert.True(response.IsValid);

        var fake = Assert.IsType<FakeLlmClient>(client);

        Assert.Same(request, fake.LastRequest);

        var captured = Assert.IsType<LlmRequestDto>(fake.LastRequest);

        Assert.Collection(
            captured.Messages,
            message =>
            {
                Assert.Equal(LlmRole.System, message.Role);
                Assert.Equal("Answer in English", message.Content);
            },
            message =>
            {
                Assert.Equal(LlmRole.User, message.Role);
                Assert.Equal("Hello", message.Content);
            });
        Assert.Equal(tool, Assert.Single(captured.Tools!));
    }

    [Fact]
    public void LlmResponseDto_IsValid_WhenContentOrToolUsesExist()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var toolUse = new LlmToolUseDto(
            "call_1",
            "text_statistics",
            """{"text":"hola"}""");

        //---------------------------------------------------------------------------------------------------------------- Act and Assert
        Assert.True(new LlmResponseDto("Hello").IsValid);
        Assert.True(new LlmResponseDto(null, [toolUse]).IsValid);
        Assert.False(new LlmResponseDto(null).IsValid);
        Assert.False(new LlmResponseDto("  ").IsValid);
    }

    [Fact]
    public async Task CompleteAsync_WithCanceledToken_Throws()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        ILlmClient client = new FakeLlmClient();
        using var cancellation = new CancellationTokenSource();

        await cancellation.CancelAsync();

        //---------------------------------------------------------------------------------------------------------------- Act and Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.CompleteAsync(
                new LlmRequestDto([new LlmMessageDto(LlmRole.User, "Hello")]),
                cancellation.Token));
    }
}
