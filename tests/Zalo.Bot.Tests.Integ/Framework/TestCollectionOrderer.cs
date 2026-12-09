using Xunit.Abstractions;

namespace Zalo.Bot.Tests.Integ.Framework;

public sealed class TestCollectionOrderer : ITestCollectionOrderer
{
    private readonly string[] _orderedCollections =
    [
        // Interactive & polling first
        Constants.TestCollections.GettingUpdates,
        Constants.TestCollections.Webhook,
        // Message sending & media
        Constants.TestCollections.SendTextMessage,
        Constants.TestCollections.SendPhotoMessage,
        Constants.TestCollections.SendVoiceMessage,
        Constants.TestCollections.SendFileMessage,
        Constants.TestCollections.SendStickerAndAction,
        // Error handling
        Constants.TestCollections.Exceptions,
    ];

    public IEnumerable<ITestCollection> OrderTestCollections(IEnumerable<ITestCollection> testCollections)
        => testCollections.OrderBy(FindExecutionOrder);

    private int FindExecutionOrder(ITestCollection collection)
    {
        int order = Array.IndexOf(_orderedCollections, collection.DisplayName);
        if (order < 0)
        {
            throw new ArgumentException(
                $"Collection \"{collection.DisplayName}\" not found in execution list.",
                nameof(collection)
            );
        }

        return order;
    }
}
