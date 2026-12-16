using AI.Application.Assistant;
using AI.Application.Conversations;
using AI.Application.Llm;
using AI.Domain.Conversations;
using AI.Infrastructure.Conversations;
using AI.Tests.Llm;

namespace AI.Tests.Assistant;

public class AssistantServiceTests
{
    private const string UserId = "user-123";

    [Fact]
    public async Task QueryAsync_IncludesHistoryAndPersistsMessages()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var repository = new InMemoryConversationRepository();
        var conversations = new ConversationService(repository);
        var llm = new FakeLlmClient();
        var service = new AssistantService(repository, llm);
        var created = await conversations.CreateAsync("History conversation", UserId);
        await conversations.AddMessageAsync(created.Id, UserId, MessageRole.User, "First question");
        await conversations.AddMessageAsync(created.Id, UserId, MessageRole.Assistant, "First answer");

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await service.QueryAsync(created.Id, "  Second question  ", UserId);

        //---------------------------------------------------------------------------------------------------------------- Assert
        var stored = await repository.FindByIdAsync(created.Id);

        Assert.NotNull(result);
        Assert.Equal(created.Id, result.ConversationId);
        Assert.Contains("Second question", result.Answer);
        Assert.NotNull(llm.LastRequest);
        Assert.Contains("User: First question", llm.LastRequest.Prompt);
        Assert.Contains("Assistant: First answer", llm.LastRequest.Prompt);
        Assert.EndsWith("User: Second question", llm.LastRequest.Prompt);
        Assert.NotNull(stored);
        Assert.Equal(4, stored.Messages.Count);
        Assert.Equal(MessageRole.User, stored.Messages[2].Role);
        Assert.Equal("Second question", stored.Messages[2].Content);
        Assert.Equal(MessageRole.Assistant, stored.Messages[3].Role);
        Assert.Equal(result.Answer, stored.Messages[3].Content);
    }

    [Fact]
    public async Task QueryAsync_ReturnsNullForAnotherUser()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var repository = new InMemoryConversationRepository();
        var conversations = new ConversationService(repository);
        var llm = new FakeLlmClient();
        var service = new AssistantService(repository, llm);
        var created = await conversations.CreateAsync("Private conversation", UserId);

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await service.QueryAsync(created.Id, "Hello", "another-user");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Null(result);
        Assert.Null(llm.LastRequest);
        var stored = await repository.FindByIdAsync(created.Id);
        Assert.Empty(stored!.Messages);
    }

    [Fact]
    public async Task QueryAsync_WhenProviderFails_DoesNotPersistMessages()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var repository = new InMemoryConversationRepository();
        var conversations = new ConversationService(repository);
        var service = new AssistantService(repository,
            new StubLlmClient((_, _) => throw new LlmException(LlmFailure.ProviderError, "Provider failed.")));
        var created = await conversations.CreateAsync("Conversation", UserId);

        //---------------------------------------------------------------------------------------------------------------- Act and Assert
        await Assert.ThrowsAsync<LlmException>(() => service.QueryAsync(created.Id, "Hello", UserId));

        var stored = await repository.FindByIdAsync(created.Id);
        Assert.Empty(stored!.Messages);
    }

}
