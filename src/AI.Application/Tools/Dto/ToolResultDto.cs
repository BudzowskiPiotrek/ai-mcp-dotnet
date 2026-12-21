using AI.Application.Rag.Dto;

namespace AI.Application.Tools.Dto;

public sealed record ToolResultDto(
    string Content,
    IReadOnlyList<RagSourceDto>? Sources = null);
