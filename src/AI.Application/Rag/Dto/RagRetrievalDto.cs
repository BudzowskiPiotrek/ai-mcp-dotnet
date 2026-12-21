namespace AI.Application.Rag.Dto;

public sealed record RagRetrievalDto(
    bool HasContext,
    IReadOnlyList<RagSourceDto> Sources);
