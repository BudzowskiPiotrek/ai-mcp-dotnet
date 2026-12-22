using AI.Application.Assistant.Dto;
using AI.Api.Authentication;
using AI.Api.Authorization;
using AI.Api.Contracts.Assistant;
using AI.Application.Assistant;
using AI.Application.Llm;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AI.Api.Controllers;

[ApiController]
[Route("api/v1/assistant")]
public sealed class AssistantController : ControllerBase
{
    #region Fields
    private readonly AssistantService _assistant;
    #endregion

    #region Constructors
    public AssistantController(AssistantService assistant)
    {
        _assistant = assistant;
    }
    #endregion

    #region Methods
    [HttpPost("query")]
    [Authorize(Policy = ApiScopes.ConversationsWrite)]
    [ProducesResponseType<AssistantResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status504GatewayTimeout)]
    public async Task<ActionResult<AssistantResponseDto>> Query(
        AssistantQueryRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(UserContextClaims.UserId)?.Value;

        if (userId is null)
        {
            return Forbid();
        }

        try
        {
            var response = await _assistant.QueryAsync(
                request.ConversationId,
                request.Prompt,
                userId,
                cancellationToken);

            return response is null ? NotFound() : Ok(response);
        }
        catch (LlmException exception)
        {
            return MapLlmFailure(exception);
        }
        catch (AssistantException)
        {
            return MapAssistantFailure();
        }
    }
    #endregion

    #region Private Methods
    private ActionResult<AssistantResponseDto> MapAssistantFailure()
    {
        return Problem(
            statusCode: StatusCodes.Status502BadGateway,
            title: "Assistant error",
            detail: "The assistant could not complete the request.");
    }

    private ActionResult<AssistantResponseDto> MapLlmFailure(LlmException exception)
    {
        return exception.Failure switch
        {
            LlmFailure.NotConfigured => Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "LLM provider unavailable",
                detail: "The LLM provider is not configured."),
            LlmFailure.Timeout => Problem(
                statusCode: StatusCodes.Status504GatewayTimeout,
                title: "LLM provider timeout",
                detail: "The LLM provider did not respond in time."),
            LlmFailure.ProviderError => Problem(
                statusCode: StatusCodes.Status502BadGateway,
                title: "LLM provider error",
                detail: "The LLM provider returned an error."),
            _ => Problem(
                statusCode: StatusCodes.Status502BadGateway,
                title: "LLM provider error",
                detail: "The LLM provider returned an invalid response.")
        };
    }
    #endregion
}
