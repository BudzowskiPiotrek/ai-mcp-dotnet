namespace AI.Application.Documents.Dto;

public sealed record IngestDocumentResultDto(
    Guid DocumentId,
    string FileName,
    int ChunkCount,
    IReadOnlyList<DocumentChunkDto> Chunks);
