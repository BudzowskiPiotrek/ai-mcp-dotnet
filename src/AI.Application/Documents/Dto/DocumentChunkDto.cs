namespace AI.Application.Documents.Dto;

public sealed record DocumentChunkDto(
    Guid Id,
    int Index,
    string Text,
    int Length);
