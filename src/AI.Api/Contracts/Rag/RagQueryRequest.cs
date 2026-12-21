using System.ComponentModel.DataAnnotations;

namespace AI.Api.Contracts.Rag;

public sealed class RagQueryRequest
{
    [Required]
    [StringLength(8000, MinimumLength = 1)]
    public string Question { get; init; } = string.Empty;

    public Dictionary<string, string>? MetadataFilters { get; init; }
}
