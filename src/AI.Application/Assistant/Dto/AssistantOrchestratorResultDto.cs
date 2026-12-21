using AI.Application.Rag.Dto;

namespace AI.Application.Assistant.Dto;

public sealed record AssistantOrchestratorResultDto(
    string Answer,
    IReadOnlyList<RagSourceDto> Sources);
