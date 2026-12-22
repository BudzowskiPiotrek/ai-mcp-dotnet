using AI.Application.Assistant.Dto;
using AI.Application.Conversations;
using AI.Application.Llm.Dto;
using AI.Domain.Conversations;

namespace AI.Application.Assistant;

public sealed class AssistantService
{
    private const string SystemPrompt = "You are a helpful assistant.....tbc";

    private readonly IConversationRepository _repository;
    private readonly AssistantOrchestrator _orchestrator;

    public AssistantService(
        IConversationRepository repository,
        AssistantOrchestrator orchestrator)
    {
        _repository = repository;
        _orchestrator = orchestrator;
    }

    public async Task<AssistantResponseDto?> QueryAsync(
        Guid conversationId,
        string prompt,
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(prompt))
        {
            throw new ArgumentException("Prompt cannot be empty.", nameof(prompt));
        }

        var conversation = await _repository.FindByIdAsync(conversationId, cancellationToken);

        if (conversation is null || !string.Equals(conversation.UserId, userId, StringComparison.Ordinal))
        {
            return null;
        }

        var normalizedPrompt = prompt.Trim();

        if (normalizedPrompt.Length > Message.ContentMaxLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(prompt),
                $"Prompt cannot exceed {Message.ContentMaxLength} characters.");
        }

        var answer = await _orchestrator.ExecuteAsync(
            BuildHistory(conversation),
            normalizedPrompt,
            cancellationToken);

        var now = DateTimeOffset.UtcNow;

        conversation.AddMessage(MessageRole.User, normalizedPrompt, now);
        var assistantMessage = conversation.AddMessage(
            MessageRole.Assistant,
            answer,
            now);

        await _repository.UpdateAsync(conversation, cancellationToken);

        return new AssistantResponseDto(
            conversation.Id,
            assistantMessage.Content,
            assistantMessage.CreatedAt);
    }

    private static IReadOnlyList<LlmMessageDto> BuildHistory(Conversation conversation)
    {
        var messages = new List<LlmMessageDto>(conversation.Messages.Count + 1)
        {
            new(LlmRole.System, SystemPrompt)
        };

        foreach (var message in conversation.Messages)
        {
            var role = message.Role == MessageRole.User
                ? LlmRole.User
                : LlmRole.Assistant;

            messages.Add(new LlmMessageDto(role, message.Content));
        }

        return messages;
    }
}
