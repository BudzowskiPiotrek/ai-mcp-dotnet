using AI.Application.Conversations;
using AI.Domain.Conversations;
using AI.Infrastructure.Conversations;

namespace AI.Tests.Conversations;

public class ConversationServiceTests
{
    private const string UserId = "user-123";

    [Fact]
    public async Task CreateAsync_SavesTrimmedTitleAndUser()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var repository = new InMemoryConversationRepository();
        var service = new ConversationService(repository);
        var before = DateTimeOffset.UtcNow;

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await service.CreateAsync("  Conversation title  ", UserId);

        //---------------------------------------------------------------------------------------------------------------- Assert
        var after = DateTimeOffset.UtcNow;
        var stored = await repository.FindByIdAsync(result.Id);

        Assert.NotNull(stored);
        Assert.Equal("Conversation title", stored.Title);
        Assert.Equal(UserId, stored.UserId);
        Assert.Equal(result.Id, stored.Id);
        Assert.InRange(stored.CreatedAt, before, after);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_RejectsEmptyTitle(string title)
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var service = new ConversationService(new InMemoryConversationRepository());

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Record.ExceptionAsync(
            () => service.CreateAsync(title, UserId));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.IsType<ArgumentException>(exception);
    }

    [Fact]
    public async Task GetAsync_ReturnsConversationWhenFound()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var service = new ConversationService(new InMemoryConversationRepository());
        var created = await service.CreateAsync("Existing conversation", UserId);

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await service.GetAsync(created.Id, UserId);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(created, result);
    }

    [Fact]
    public async Task GetAsync_ReturnsNullWhenNotFound()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var service = new ConversationService(new InMemoryConversationRepository());

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await service.GetAsync(Guid.NewGuid(), UserId);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetAsync_ReturnsNullForAnotherUser()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var service = new ConversationService(new InMemoryConversationRepository());
        var created = await service.CreateAsync("Private conversation", UserId);

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await service.GetAsync(created.Id, "another-user");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task AddMessageAsync_AppendsMessageForOwner()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var repository = new InMemoryConversationRepository();
        var service = new ConversationService(repository);
        var created = await service.CreateAsync("Conversation with messages", UserId);

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await service.AddMessageAsync(
            created.Id,
            UserId,
            MessageRole.User,
            "  Hello  ");

        //---------------------------------------------------------------------------------------------------------------- Assert
        var stored = await repository.FindByIdAsync(created.Id);

        Assert.NotNull(result);
        Assert.Equal(MessageRole.User, result.Role);
        Assert.Equal("Hello", result.Content);
        Assert.NotNull(stored);
        Assert.Single(stored.Messages);
        Assert.Equal(result.Id, stored.Messages[0].Id);
    }

    [Fact]
    public async Task AddMessageAsync_ReturnsNullForAnotherUser()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var service = new ConversationService(new InMemoryConversationRepository());
        var created = await service.CreateAsync("Private conversation", UserId);

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await service.AddMessageAsync(
            created.Id,
            "another-user",
            MessageRole.User,
            "Hello");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task AddMessageAsync_RejectsEmptyContent()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var service = new ConversationService(new InMemoryConversationRepository());
        var created = await service.CreateAsync("Conversation", UserId);

        //---------------------------------------------------------------------------------------------------------------- Act
        var exception = await Record.ExceptionAsync(
            () => service.AddMessageAsync(
                created.Id,
                UserId,
                MessageRole.User,
                "   "));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.IsType<ArgumentException>(exception);
    }

    [Fact]
    public async Task GetMessagesAsync_ReturnsMessagesInOrder()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var service = new ConversationService(new InMemoryConversationRepository());
        var created = await service.CreateAsync("Conversation history", UserId);
        await service.AddMessageAsync(
            created.Id,
            UserId,
            MessageRole.User,
            "First message");
        await service.AddMessageAsync(
            created.Id,
            UserId,
            MessageRole.Assistant,
            "Second message");

        //---------------------------------------------------------------------------------------------------------------- Act
        var messages = await service.GetMessagesAsync(created.Id, UserId);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.NotNull(messages);
        Assert.Collection(
            messages,
            message =>
            {
                Assert.Equal(MessageRole.User, message.Role);
                Assert.Equal("First message", message.Content);
            },
            message =>
            {
                Assert.Equal(MessageRole.Assistant, message.Role);
                Assert.Equal("Second message", message.Content);
            });
    }

    [Fact]
    public async Task GetMessagesAsync_ReturnsNullForAnotherUser()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var service = new ConversationService(new InMemoryConversationRepository());
        var created = await service.CreateAsync("Private conversation", UserId);

        //---------------------------------------------------------------------------------------------------------------- Act
        var messages = await service.GetMessagesAsync(created.Id, "another-user");

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Null(messages);
    }
}
