using AI.Api.Contracts.Rag;
using AI.Application.Embeddings;
using AI.Application.Llm;
using AI.Application.Rag;
using AI.Application.Rag.Dto;
using AI.Application.Vectors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AI.Api.Controllers;

[ApiController]
[Route("api/v1/rag")]
public sealed class RagController : ControllerBase
{
    #region Fields
    private readonly RagService _rag;
    #endregion

    #region Constructors
    public RagController(RagService rag)
    {
        _rag = rag;
    }
    #endregion

    #region Methods
    [HttpPost("query")]
    [Authorize]
    [ProducesResponseType<RagAnswerDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status504GatewayTimeout)]
    public async Task<ActionResult<RagAnswerDto>> Query(
        RagQueryRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await _rag.QueryAsync(
                request.Question,
                request.MetadataFilters,
                cancellationToken);

            return Ok(response);
        }
        catch (ArgumentException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);

            return ValidationProblem(ModelState);
        }
        catch (EmbeddingException exception)
        {
            return MapEmbeddingFailure(exception);
        }
        catch (VectorStoreException exception)
        {
            return MapVectorStoreFailure(exception);
        }
        catch (LlmException exception)
        {
            return MapLlmFailure(exception);
        }
    }
    #endregion

    #region Private Methods
    private ActionResult<RagAnswerDto> MapEmbeddingFailure(EmbeddingException exception)
    {
        return exception.Failure switch
        {
            EmbeddingFailure.NotConfigured => Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Embedding provider unavailable",
                detail: "The embedding provider is not configured."),
            EmbeddingFailure.Timeout => Problem(
                statusCode: StatusCodes.Status504GatewayTimeout,
                title: "Embedding provider timeout",
                detail: "The embedding provider did not respond in time."),
            EmbeddingFailure.ProviderError => Problem(
                statusCode: StatusCodes.Status502BadGateway,
                title: "Embedding provider error",
                detail: "The embedding provider returned an error."),
            EmbeddingFailure.InvalidResponse => Problem(
                statusCode: StatusCodes.Status502BadGateway,
                title: "Embedding provider error",
                detail: "The embedding provider returned an invalid response."),
            _ => Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid embedding request",
                detail: "The embedding request is invalid.")
        };
    }

    private ActionResult<RagAnswerDto> MapVectorStoreFailure(VectorStoreException exception)
    {
        return exception.Failure switch
        {
            VectorStoreFailure.InvalidInput => Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid retrieval request",
                detail: "The document retrieval request is invalid."),
            _ => Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Retrieval service unavailable",
                detail: "The document retrieval service is unavailable.")
        };
    }

    private ActionResult<RagAnswerDto> MapLlmFailure(LlmException exception)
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
