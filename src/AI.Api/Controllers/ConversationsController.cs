using AI.Api.Contracts.Conversations;
using AI.Api.Authorization;
using AI.Application.Conversations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AI.Api.Controllers;

[ApiController]
[Route("api/v1/conversations")]
public sealed class ConversationsController : ControllerBase
{
    private readonly ConversationService _conversations;

    public ConversationsController(ConversationService conversations)
    {
        _conversations = conversations;
    }

    [HttpPost]
    [Authorize(Policy = ApiScopes.ConversationsWrite)]
    [ProducesResponseType<ConversationDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ConversationDto>> Create(
        CreateConversationRequest request,
        CancellationToken cancellationToken)
    {
        var conversation = await _conversations.CreateAsync(
            request.Title,
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = conversation.Id }, conversation);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = ApiScopes.ConversationsRead)]
    [ProducesResponseType<ConversationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConversationDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var conversation = await _conversations.GetAsync(id, cancellationToken);

        return conversation is null ? NotFound() : Ok(conversation);
    }
}
