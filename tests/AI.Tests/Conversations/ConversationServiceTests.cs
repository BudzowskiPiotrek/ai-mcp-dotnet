using AI.Application.Conversations;
using AI.Infrastructure.Conversations;

namespace AI.Tests.Conversations;

public class ConversationServiceTests
{
    [Fact]
    public async Task CreateAsync_SavesTrimmedTitleAndReturnsConversation()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var repository = new InMemoryConversationRepository();
        var service = new ConversationService(repository);
        var before = DateTimeOffset.UtcNow;

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await service.CreateAsync("  Conversation title  ");

        //---------------------------------------------------------------------------------------------------------------- Assert
        var after = DateTimeOffset.UtcNow;
        var stored = await repository.FindByIdAsync(result.Id);

        Assert.NotNull(stored);
        Assert.Equal("Conversation title", stored.Title);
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
        var exception = await Record.ExceptionAsync(() => service.CreateAsync(title));

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.IsType<ArgumentException>(exception);
    }

    [Fact]
    public async Task GetAsync_ReturnsConversationWhenFound()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var service = new ConversationService(new InMemoryConversationRepository());
        var created = await service.CreateAsync("Existing conversation");

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await service.GetAsync(created.Id);

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(created, result);
    }

    [Fact]
    public async Task GetAsync_ReturnsNullWhenNotFound()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        var service = new ConversationService(new InMemoryConversationRepository());

        //---------------------------------------------------------------------------------------------------------------- Act
        var result = await service.GetAsync(Guid.NewGuid());

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Null(result);
    }
}
