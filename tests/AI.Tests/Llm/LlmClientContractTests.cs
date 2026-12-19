using AI.Application.Llm.Dto;
using AI.Application.Llm;

namespace AI.Tests.Llm;

public class LlmClientContractTests
{
    [Fact]
    public async Task CompleteAsync_ReturnsResponseAndCapturesRequest()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        ILlmClient client = new FakeLlmClient();
        var request = new LlmRequestDto("Hello", "Answer in English");

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.CompleteAsync(request);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal("Response to: Hello", response.Content);

        var fake = Assert.IsType<FakeLlmClient>(client);

        Assert.Same(request, fake.LastRequest);
        Assert.Equal("Hello", fake.LastRequest?.Prompt);
        Assert.Equal("Answer in English", fake.LastRequest?.SystemPrompt);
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
            client.CompleteAsync(new LlmRequestDto("Hello"), cancellation.Token));
    }
}
