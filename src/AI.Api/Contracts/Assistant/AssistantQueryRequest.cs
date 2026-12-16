using System.ComponentModel.DataAnnotations;

namespace AI.Api.Contracts.Assistant;

public sealed class AssistantQueryRequest
{
    [Required]
    public Guid ConversationId { get; init; }

    [Required]
    [StringLength(8000, MinimumLength = 1)]
    public string Prompt { get; init; } = string.Empty;
}
