using AI.Application.Llm.Dto;
using AI.Application.Tools.Dto;

namespace AI.Application.Tools;

public interface IAssistantTool
{
    LlmToolDto Definition { get; }

    Task<ToolResultDto> ExecuteAsync(string argumentsJson, CancellationToken cancellationToken = default);
}
