using AI.Application.Llm.Dto;

namespace AI.Application.Tools;

public sealed class AssistantToolRegistry
{
    private readonly IReadOnlyDictionary<string, IAssistantTool> _tools;

    public AssistantToolRegistry(
        IEnumerable<IAssistantTool> tools,
        ToolsOptions options)
    {
        var enabledTools = (options.Enabled ?? [])
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .ToHashSet(StringComparer.Ordinal);

        _tools = tools
            .Where(tool => enabledTools.Contains(tool.Definition.Name))
            .ToDictionary(tool => tool.Definition.Name, StringComparer.Ordinal);
    }

    public IReadOnlyList<LlmToolDto> GetAvailableTools()
    {
        return _tools.Values
            .Select(tool => tool.Definition)
            .ToList();
    }

    public IAssistantTool? Find(string name)
    {
        return _tools.GetValueOrDefault(name);
    }
}
