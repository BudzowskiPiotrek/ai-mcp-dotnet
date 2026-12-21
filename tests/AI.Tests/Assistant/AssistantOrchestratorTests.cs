using AI.Application.Assistant;
using AI.Application.Llm;
using AI.Application.Llm.Dto;
using AI.Application.Rag.Dto;
using AI.Application.Tools;
using AI.Application.Tools.Dto;
using AI.Tests.Llm;

namespace AI.Tests.Assistant;

public class AssistantOrchestratorTests
{
    [Fact]
    public async Task ExecuteAsync_WithDirectResponse_ReturnsAnswerWithoutTools()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var requests = new List<LlmRequestDto>();
        var llm = new StubLlmClient((request, _) =>
        {
            requests.Add(request);
            return Task.FromResult(new LlmResponseDto("Direct answer"));
        });
        var tool = new RecordingTool("rag_search");
        var orchestrator = CreateOrchestrator(llm, [tool], ["rag_search"]);
        var history = new[]
        {
            new LlmMessageDto(LlmRole.System, "System prompt"),
            new LlmMessageDto(LlmRole.User, "Previous question"),
            new LlmMessageDto(LlmRole.Assistant, "Previous answer")
        };

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await orchestrator.ExecuteAsync(history, "  New question  ");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal("Direct answer", result.Answer);
        Assert.Empty(result.Sources);
        Assert.Equal(0, tool.ExecutionCount);

        var request = Assert.Single(requests);
        Assert.Equal(4, request.Messages.Count);
        Assert.Equal(LlmRole.System, request.Messages[0].Role);
        Assert.Equal("Previous question", request.Messages[1].Content);
        Assert.Equal(LlmRole.Assistant, request.Messages[2].Role);
        Assert.Equal(LlmRole.User, request.Messages[3].Role);
        Assert.Equal("New question", request.Messages[3].Content);
        Assert.Equal("rag_search", Assert.Single(request.Tools!).Name);
    }

    [Fact]
    public async Task ExecuteAsync_WithAllowedTool_ExecutesToolAndReturnsFinalResponse()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var source = new RagSourceDto(Guid.NewGuid(), 0.9, Guid.NewGuid(), "manual.md", 0, "Relevant fragment");
        var tool = new RecordingTool("rag_search", new ToolResultDto("Tool result", [source]));
        var requests = new List<LlmRequestDto>();
        var responses = new Queue<LlmResponseDto>(
        [
            new LlmResponseDto(
                null,
                [new LlmToolUseDto("call_1", "rag_search", """{"query":"manual"}""")]),
            new LlmResponseDto("Answer using tool")
        ]);
        var llm = new StubLlmClient((request, _) =>
        {
            requests.Add(request);
            return Task.FromResult(responses.Dequeue());
        });
        var orchestrator = CreateOrchestrator(llm, [tool], ["rag_search"]);

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await orchestrator.ExecuteAsync([], "Question");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal("Answer using tool", result.Answer);
        Assert.Equal(1, tool.ExecutionCount);
        Assert.Equal("""{"query":"manual"}""", Assert.Single(tool.Arguments));
        Assert.Equal(source, Assert.Single(result.Sources));

        Assert.Equal(2, requests.Count);
        var secondRequest = requests[1];
        Assert.Equal(3, secondRequest.Messages.Count);
        Assert.Equal(LlmRole.Assistant, secondRequest.Messages[1].Role);
        Assert.Equal("call_1", Assert.Single(secondRequest.Messages[1].ToolUses!).Id);

        var toolMessage = secondRequest.Messages[2];
        Assert.Equal(LlmRole.Tool, toolMessage.Role);
        Assert.Equal("call_1", toolMessage.ToolCallId);
        Assert.Equal("rag_search", toolMessage.ToolName);
        Assert.Equal("Tool result", toolMessage.Content);
    }

    [Theory]
    [InlineData("rag_search", false)]
    [InlineData("other", true)]
    public async Task ExecuteAsync_WithUnavailableTool_RejectsWithoutExecutingTool(
        string toolName,
        bool enableRegisteredTool)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var tool = new RecordingTool("rag_search");
        var llm = new StubLlmClient((_, _) => Task.FromResult(new LlmResponseDto(null, [new LlmToolUseDto("call_1", toolName, "{}")])));
        var orchestrator = CreateOrchestrator(llm, [tool], enableRegisteredTool ? ["rag_search"] : []);

        //---------------------------------------------------------------------------------------------------------------- Act and Assert
        var exception = await Assert.ThrowsAsync<AssistantException>(() => orchestrator.ExecuteAsync([], "Question"));

        Assert.Equal(AssistantFailure.ToolNotAllowed, exception.Failure);
        Assert.Equal(0, tool.ExecutionCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenMaxToolIterationsExceeded_StopsBeforeExecutingExtraTool()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var tool = new RecordingTool("rag_search");
        var llmCalls = 0;
        var llm = new StubLlmClient((_, _) =>
        {
            llmCalls++;
            return Task.FromResult(new LlmResponseDto(
                null,
                [new LlmToolUseDto($"call_{llmCalls}", "rag_search", "{}")]));
        });
        var orchestrator = CreateOrchestrator(
            llm,
            [tool],
            ["rag_search"],
            maxToolIterations: 1);

        //---------------------------------------------------------------------------------------------------------------- Act and Assert
        var exception = await Assert.ThrowsAsync<AssistantException>(() => orchestrator.ExecuteAsync([], "Question"));

        Assert.Equal(AssistantFailure.MaxToolIterationsExceeded, exception.Failure);
        Assert.Equal(1, tool.ExecutionCount);
        Assert.Equal(2, llmCalls);
    }

    [Fact]
    public async Task ExecuteAsync_WhenToolThrows_ThrowsControlledException()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var tool = new RecordingTool("rag_search", exception: new InvalidOperationException("Sensitive tool detail"));
        var llm = new StubLlmClient((_, _) => Task.FromResult(new LlmResponseDto(null, [new LlmToolUseDto("call_1", "rag_search", "{}")])));
        var orchestrator = CreateOrchestrator(llm, [tool], ["rag_search"]);

        //---------------------------------------------------------------------------------------------------------------- Act and Assert
        var exception = await Assert.ThrowsAsync<AssistantException>(() => orchestrator.ExecuteAsync([], "Question"));

        Assert.Equal(AssistantFailure.ToolExecutionFailed, exception.Failure);
        Assert.DoesNotContain("Sensitive", exception.Message);
    }

    [Fact]
    public async Task ExecuteAsync_WhenLlmReturnsInvalidResponse_ThrowsLlmException()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var llm = new StubLlmClient((_, _) => Task.FromResult(new LlmResponseDto(null)));
        var orchestrator = CreateOrchestrator(llm, [], []);

        //---------------------------------------------------------------------------------------------------------------- Act and Assert
        var exception = await Assert.ThrowsAsync<LlmException>(() => orchestrator.ExecuteAsync([], "Question"));

        Assert.Equal(LlmFailure.InvalidResponse, exception.Failure);
    }

    private static AssistantOrchestrator CreateOrchestrator(
        ILlmClient llmClient,
        IEnumerable<IAssistantTool> tools,
        string[] enabledTools,
        int maxToolIterations = 4)
    {
        var registry = new AssistantToolRegistry(tools, new ToolsOptions { Enabled = enabledTools });

        return new AssistantOrchestrator(llmClient, registry, new AssistantOptions { MaxToolIterations = maxToolIterations });
    }

    private sealed class RecordingTool : IAssistantTool
    {
        private readonly ToolResultDto _result;
        private readonly Exception? _exception;

        public RecordingTool(
            string name,
            ToolResultDto? result = null,
            Exception? exception = null)
        {
            Definition = new LlmToolDto(name, "Test tool.", """{"type":"object"}""");
            _result = result ?? new ToolResultDto("Tool result");
            _exception = exception;
        }

        public LlmToolDto Definition { get; }

        public List<string> Arguments { get; } = [];

        public int ExecutionCount => Arguments.Count;

        public Task<ToolResultDto> ExecuteAsync(
            string argumentsJson,
            CancellationToken cancellationToken = default)
        {
            Arguments.Add(argumentsJson);

            if (_exception is not null)
            {
                throw _exception;
            }

            return Task.FromResult(_result);
        }
    }
}
