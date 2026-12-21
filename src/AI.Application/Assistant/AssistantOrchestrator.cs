using AI.Application.Assistant.Dto;
using AI.Application.Llm;
using AI.Application.Llm.Dto;
using AI.Application.Rag.Dto;
using AI.Application.Tools;
using AI.Application.Tools.Dto;

namespace AI.Application.Assistant;

public sealed class AssistantOrchestrator
{
    private readonly ILlmClient _llmClient;
    private readonly AssistantToolRegistry _toolRegistry;
    private readonly AssistantOptions _options;

    public AssistantOrchestrator(
        ILlmClient llmClient,
        AssistantToolRegistry toolRegistry,
        AssistantOptions options)
    {
        _llmClient = llmClient;
        _toolRegistry = toolRegistry;
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public async Task<AssistantOrchestratorResultDto> ExecuteAsync(
        IReadOnlyList<LlmMessageDto> history,
        string prompt,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(history);

        if (string.IsNullOrWhiteSpace(prompt))
        {
            throw new ArgumentException("Prompt cannot be empty.", nameof(prompt));
        }

        var messages = new List<LlmMessageDto>(history)
        {
            new(LlmRole.User, prompt.Trim())
        };

        var tools = _toolRegistry.GetAvailableTools();
        var sources = new List<RagSourceDto>();
        var toolIterations = 0;

        while (true)
        {
            var response = await _llmClient.CompleteAsync(
                new LlmRequestDto(messages, tools),
                cancellationToken);

            if (response is null || !response.IsValid)
            {
                throw new LlmException(
                    LlmFailure.InvalidResponse,
                    "The LLM provider returned an invalid response.");
            }

            if (response.ToolUses is not { Count: > 0 } toolUses)
            {
                return new AssistantOrchestratorResultDto(
                    response.Content!,
                    sources);
            }

            if (toolIterations >= _options.MaxToolIterations)
            {
                throw new AssistantException(
                    AssistantFailure.MaxToolIterationsExceeded,
                    "The assistant exceeded the maximum number of tool iterations.");
            }

            var resolvedTools = ResolveTools(toolUses);
            toolIterations++;

            messages.Add(new LlmMessageDto(
                LlmRole.Assistant,
                response.Content,
                toolUses));

            foreach (var (toolUse, tool) in resolvedTools)
            {
                var result = await ExecuteToolAsync(toolUse, tool, cancellationToken);

                if (result.Sources is { Count: > 0 })
                {
                    sources.AddRange(result.Sources);
                }

                messages.Add(new LlmMessageDto(
                    LlmRole.Tool,
                    result.Content,
                    ToolCallId: toolUse.Id,
                    ToolName: toolUse.Name));
            }
        }
    }

    private List<(LlmToolUseDto ToolUse, IAssistantTool Tool)> ResolveTools(
        IReadOnlyList<LlmToolUseDto> toolUses)
    {
        var resolved = new List<(LlmToolUseDto ToolUse, IAssistantTool Tool)>(toolUses.Count);

        foreach (var toolUse in toolUses)
        {
            var tool = string.IsNullOrWhiteSpace(toolUse.Name)
                ? null
                : _toolRegistry.Find(toolUse.Name);

            if (tool is null)
            {
                throw new AssistantException(
                    AssistantFailure.ToolNotAllowed,
                    "The assistant requested an unavailable tool.");
            }

            resolved.Add((toolUse, tool));
        }

        return resolved;
    }

    private static async Task<ToolResultDto> ExecuteToolAsync(
        LlmToolUseDto toolUse,
        IAssistantTool tool,
        CancellationToken cancellationToken)
    {
        ToolResultDto? result;

        try
        {
            result = await tool.ExecuteAsync(toolUse.ArgumentsJson, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            throw new AssistantException(
                AssistantFailure.ToolExecutionFailed,
                "The assistant tool failed.");
        }

        if (result is null)
        {
            throw new AssistantException(
                AssistantFailure.ToolExecutionFailed,
                "The assistant tool failed.");
        }

        return result;
    }
}
