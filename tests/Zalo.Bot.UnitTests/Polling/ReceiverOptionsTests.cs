using Zalo.Bot.Polling;

namespace Zalo.Bot.UnitTests.Polling;

/// <summary>Validation of ReceiverOptions (Limit 1–100, default TimeoutSeconds = 25).</summary>
public class ReceiverOptionsTests
{
    [Fact]
    public void Should_ThrowLocally_When_LimitOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReceiverOptions { Limit = 0 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReceiverOptions { Limit = 101 });
    }

    [Fact]
    public void Should_AcceptBoundaryLimits_When_LimitIs1Or100()
    {
        Assert.Equal(1, new ReceiverOptions { Limit = 1 }.Limit);
        Assert.Equal(100, new ReceiverOptions { Limit = 100 }.Limit);
    }

    [Fact]
    public void Should_DefaultToLongPoll25_AndLimit100_When_OptionsFresh()
    {
        ReceiverOptions options = new();

        Assert.Equal(100, options.Limit);
        Assert.Equal(25, options.TimeoutSeconds); // long-poll default, 0 = short polling
        Assert.False(options.DropPendingUpdates);
        Assert.Null(options.Offset);
    }
}
