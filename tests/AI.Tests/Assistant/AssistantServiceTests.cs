using AI.Application.Assistant;
using AI.Application.Conversations;
using AI.Application.Llm;
using AI.Application.Llm.Dto;
using AI.Application.Tools;
using AI.Application.Tools.Dto;
using AI.Domain.Conversations;
using AI.Tests.Conversations;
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
        var service = new AssistantService(repository, CreateOrchestrator(llm, [], []));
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
        Assert.Equal(4, llm.LastRequest.Messages.Count);
        Assert.Equal(LlmRole.System, llm.LastRequest.Messages[0].Role);
        Assert.Equal(LlmRole.User, llm.LastRequest.Messages[1].Role);
        Assert.Equal("First question", llm.LastRequest.Messages[1].Content);
        Assert.Equal(LlmRole.Assistant, llm.LastRequest.Messages[2].Role);
        Assert.Equal("First answer", llm.LastRequest.Messages[2].Content);
        Assert.Equal(LlmRole.User, llm.LastRequest.Messages[3].Role);
        Assert.Equal("Second question", llm.LastRequest.Messages[3].Content);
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
        var service = new AssistantService(repository, CreateOrchestrator(llm, [], []));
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
        var llm = new StubLlmClient((_, _) => throw new LlmException(LlmFailure.ProviderError, "Provider failed."));
        var service = new AssistantService(repository, CreateOrchestrator(llm, [], []));
        var created = await conversations.CreateAsync("Conversation", UserId);

        //---------------------------------------------------------------------------------------------------------------- Act and Assert
        await Assert.ThrowsAsync<LlmException>(() => service.QueryAsync(created.Id, "Hello", UserId));

        var stored = await repository.FindByIdAsync(created.Id);
        Assert.Empty(stored!.Messages);
    }

    [Fact]
    public async Task QueryAsync_WithTool_ReturnsFinalAnswerAndPersistsOnlyFinalMessages()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var repository = new InMemoryConversationRepository();
        var conversations = new ConversationService(repository);
        var tool = new StubTool("rag_search", new ToolResultDto("""{"HasContext":true}"""));
        var requests = new List<LlmRequestDto>();
        var responses = new Queue<LlmResponseDto>(
        [
            new LlmResponseDto( null, [new LlmToolUseDto("call_1", "rag_search", """{"query":"manual"}""")]),
            new LlmResponseDto("Final answer with tool")
        ]);
        var llm = new StubLlmClient((request, _) =>
        {
            requests.Add(request);
            return Task.FromResult(responses.Dequeue());
        });
        var service = new AssistantService(repository, CreateOrchestrator(llm, [tool], ["rag_search"]));
        var created = await conversations.CreateAsync("Tool conversation", UserId);
        await conversations.AddMessageAsync(created.Id, UserId, MessageRole.User, "First question");
        await conversations.AddMessageAsync(created.Id, UserId, MessageRole.Assistant, "First answer");

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await service.QueryAsync(created.Id, "Use rag", UserId);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.NotNull(result);
        Assert.Equal("Final answer with tool", result.Answer);
        Assert.Equal(2, requests.Count);
        Assert.Equal(1, tool.ExecutionCount);
        Assert.Equal("""{"query":"manual"}""", Assert.Single(tool.Arguments));

        var stored = await repository.FindByIdAsync(created.Id);
        Assert.NotNull(stored);
        Assert.Equal(4, stored.Messages.Count);
        Assert.Equal(MessageRole.User, stored.Messages[2].Role);
        Assert.Equal("Use rag", stored.Messages[2].Content);
        Assert.Equal(MessageRole.Assistant, stored.Messages[3].Role);
        Assert.Equal("Final answer with tool", stored.Messages[3].Content);
    }

    private static AssistantOrchestrator CreateOrchestrator(
        ILlmClient llmClient,
        IEnumerable<IAssistantTool> tools,
        string[] enabledTools)
    {
        var registry = new AssistantToolRegistry(tools, new ToolsOptions { Enabled = enabledTools });

        return new AssistantOrchestrator(llmClient, registry, new AssistantOptions());
    }

    private sealed class StubTool : IAssistantTool
    {
        private readonly ToolResultDto _result;

        public StubTool(string name, ToolResultDto result)
        {
            Definition = new LlmToolDto(name, "Test tool.", """{"type":"object"}""");
            _result = result;
        }

        public LlmToolDto Definition { get; }

        public List<string> Arguments { get; } = [];

        public int ExecutionCount => Arguments.Count;

        public Task<ToolResultDto> ExecuteAsync(
            string argumentsJson,
            CancellationToken cancellationToken = default)
        {
            Arguments.Add(argumentsJson);

            return Task.FromResult(_result);
        }
    }
}
