namespace AI.Application.Documents.Dto;

public sealed record IngestDocumentRequestDto(
    Guid DocumentId,
    string FileName,
    Stream Content,
    IReadOnlyDictionary<string, string>? Metadata = null,
    int ChunkSize = 1000,
    int Overlap = 200);
