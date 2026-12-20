namespace AI.Application.Rag.Dto;

public sealed record RagSourceDto(
    Guid ChunkId,
    double Similarity,
    Guid? DocumentId,
    string? FileName,
    int? ChunkIndex,
    string Content);
