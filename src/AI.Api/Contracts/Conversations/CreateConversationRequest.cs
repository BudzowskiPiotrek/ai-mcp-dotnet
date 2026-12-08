using System.ComponentModel.DataAnnotations;

namespace AI.Api.Contracts.Conversations;

public sealed class CreateConversationRequest
{
    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Title { get; init; } = string.Empty;
}
