using AI.Application.Llm.Dto;
using AI.Application.Assistant.Dto;
using AI.Application.Conversations;
using AI.Application.Llm;
using AI.Domain.Conversations;
using System.Text;

namespace AI.Application.Assistant;

public sealed class AssistantService
{
    private const string SystemPrompt = "You are a helpful assistant.....tbc";

    private readonly IConversationRepository _repository;
    private readonly ILlmClient _llmClient;

    public AssistantService(
        IConversationRepository repository,
        ILlmClient llmClient)
    {
        _repository = repository;
        _llmClient = llmClient;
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

        var request = new LlmRequestDto(
            BuildPrompt(conversation, normalizedPrompt),
            SystemPrompt);

        var llmResponse = await _llmClient.CompleteAsync(request, cancellationToken);
        var answer = llmResponse?.Content;

        if (string.IsNullOrWhiteSpace(answer))
        {
            throw new LlmException(
                LlmFailure.InvalidResponse,
                "The LLM provider returned an empty response.");
        }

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

    private static string BuildPrompt(Conversation conversation, string prompt)
    {
        if (conversation.Messages.Count == 0)
        {
            return prompt;
        }

        var builder = new StringBuilder();

        foreach (var message in conversation.Messages)
        {
            var role = message.Role == MessageRole.User ? "User" : "Assistant";

            builder.Append(role)
                   .Append(": ")
                   .AppendLine(message.Content);
        }

        builder.Append("User: ")
               .Append(prompt);

        return builder.ToString();
    }
}
