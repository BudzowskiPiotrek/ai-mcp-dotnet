namespace AI.Application.Rag.Dto;

public sealed record RagAnswerDto(
    string Answer,
    bool HasContext,
    IReadOnlyList<RagSourceDto> Sources);
