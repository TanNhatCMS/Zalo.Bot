using Zalo.Bot.Requests;

namespace Zalo.Bot.UnitTests.Polling;

public class MockClientTests
{
    [Fact]
    public async Task WorksAsync()
    {
        MockZaloBotClient bot = new("hello-world", "foo-bar-123");
        Assert.Equal(2, bot.MessageGroupsLeft);

        Update[] updates = await bot.SendRequest(new GetUpdatesRequest());
        Assert.Equal(2, updates.Length);
        Assert.Equal(1, bot.MessageGroupsLeft);
        Assert.Equal("hello", updates[0].Text);
        Assert.Equal("world", updates[1].Text);

        updates = await bot.SendRequest(new GetUpdatesRequest());
        Assert.Equal(3, updates.Length);
        Assert.Equal(0, bot.MessageGroupsLeft);
        Assert.Equal("foo", updates[0].Text);
        Assert.Equal("bar", updates[1].Text);
        Assert.Equal("123", updates[2].Text);

        updates = await bot.SendRequest(new GetUpdatesRequest());
        Assert.Empty(updates);
        Assert.Equal(0, bot.MessageGroupsLeft);
    }

    [Fact]
    public async Task ThrowsExceptionIfExceptionToThrowIsSet()
    {
        MockZaloBotClient bot = new("foo") { Options = { ExceptionToThrow = new InvalidOperationException("Oops") } };

        InvalidOperationException ex = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await bot.SendRequest(new GetUpdatesRequest())
        );
        Assert.Equal("Oops", ex.Message);
    }
}
