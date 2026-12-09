using Xunit.Abstractions;
using Xunit.Sdk;

namespace Zalo.Bot.Tests.Integ.Framework.XunitExtensions;

/// <summary>
/// Used to capture messages to potentially be forwarded later. Messages are forwarded by
/// disposing of the message bus.
/// </summary>
public sealed class DelayedMessageBus(IMessageBus innerBus) : IMessageBus
{
    private readonly List<IMessageSinkMessage> _messages = [];

    /// <inheritdoc />
    public bool QueueMessage(IMessageSinkMessage message)
    {
        lock (_messages)
        {
            _messages.Add(message);
        }

        return true;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (IMessageSinkMessage message in _messages)
        {
            innerBus.QueueMessage(message);
        }
    }

    public Xunit.Sdk.TestFailed? FailedMessage
    {
        get
        {
            lock (_messages)
            {
                return _messages.Find(m => m is Xunit.Sdk.TestFailed) as Xunit.Sdk.TestFailed;
            }
        }
    }

    public bool ContainsException(string exceptionTypeFullName)
        => FailedMessage?.ExceptionTypes?.Contains(exceptionTypeFullName) ?? false;
}
