using AI.Application.Llm;

namespace AI.Tests.Llm;

public sealed class FakeLlmClient : ILlmClient
{
    public LlmRequest? LastRequest { get; private set; }

    public Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        LastRequest = request;

        return Task.FromResult(new LlmResponse($"Response to: {request.Prompt}"));
    }
}
