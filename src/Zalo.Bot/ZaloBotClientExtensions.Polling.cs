using Zalo.Bot.Polling;
using Zalo.Bot.Requests;

namespace Zalo.Bot;

/// <summary>Provides extension methods for <see cref="IZaloBotClient"/> that allow for
/// <see cref="Types.Update"/> polling — adapted to Zalo's <c>getUpdates</c>
/// (no AllowedUpdates; <see cref="Update.Id"/> is <see langword="long"/>; long-poll timeout is caller-configured separately from client Timeout).</summary>
public static partial class ZaloBotClientExtensions
{
    /// <summary>Drop all pending updates: short-poll once and advance the offset without dispatching them.
    /// Returns the next offset (<see cref="Update.Id"/> + 1), or <see langword="null"/> if there are no pending updates.</summary>
    /// <param name="botClient">An instance of <see cref="IZaloBotClient"/></param>
    /// <param name="cancellationToken">The cancellation token to cancel operation.</param>
    public static async Task<long?> DropPendingUpdates(this IZaloBotClient botClient, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(botClient);

        var pending = await botClient.GetUpdates(offset: null, timeoutSeconds: 0, limit: 100, cancellationToken).ConfigureAwait(false);
        if (pending.Length == 0)
        {
            return null;
        }

        await botClient.GetUpdates(offset: pending[^1].Id + 1, timeoutSeconds: 0, limit: 1, cancellationToken).ConfigureAwait(false);
        return pending[^1].Id + 1;
    }

    /// <summary>Starts receiving updates on the ThreadPool, invoking the handler for each.
    /// <para>This method does not block. A background polling loop is initiated, calling getUpdates
    /// then the handler for each update.</para></summary>
    /// <typeparam name="TUpdateHandler">The <see cref="IUpdateHandler"/> used for processing updates</typeparam>
    /// <param name="botClient">The <see cref="IZaloBotClient"/> used for making getUpdates calls</param>
    /// <param name="receiverOptions">Options used to configure getUpdates requests</param>
    /// <param name="cancellationToken">The cancellation token with which you can stop receiving</param>
    public static void StartReceiving<TUpdateHandler>(this IZaloBotClient botClient, ReceiverOptions? receiverOptions = default,
        CancellationToken cancellationToken = default) where TUpdateHandler : IUpdateHandler, new()
        => StartReceiving(botClient, new TUpdateHandler(), receiverOptions, cancellationToken);

    /// <summary>Starts receiving updates on the ThreadPool, invoking the handler for each.
    /// <para>This method does not block.</para></summary>
    /// <param name="botClient">The <see cref="IZaloBotClient"/> used for making getUpdates calls</param>
    /// <param name="updateHandler">The <see cref="IUpdateHandler"/> used for processing updates</param>
    /// <param name="receiverOptions">Options used to configure getUpdates requests</param>
    /// <param name="cancellationToken">The cancellation token with which you can stop receiving</param>
    public static void StartReceiving(this IZaloBotClient botClient, IUpdateHandler updateHandler, ReceiverOptions? receiverOptions = default,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(botClient);
        ArgumentNullException.ThrowIfNull(updateHandler);

        _ = Task.Run(async () =>
        {
            try
            {
                await ReceiveAsync(botClient, updateHandler, receiverOptions, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // ignored — dừng theo token
            }
            catch (Exception ex)
            {
                try
                {
                    await updateHandler.HandleErrorAsync(botClient, ex, HandleErrorSource.FatalError, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    // ignored
                }
            }
        }, cancellationToken);
    }

    /// <summary>Starts receiving updates on the ThreadPool, invoking the handler for each.
    /// <para>This method does not block.</para></summary>
    /// <param name="botClient">The <see cref="IZaloBotClient"/> used for making getUpdates calls</param>
    /// <param name="updateHandler">Delegate used for processing updates</param>
    /// <param name="errorHandler">Delegate used for processing polling errors (có kèm nguồn lỗi)</param>
    /// <param name="receiverOptions">Options used to configure getUpdates requests</param>
    /// <param name="cancellationToken">The cancellation token with which you can stop receiving</param>
    public static void StartReceiving(this IZaloBotClient botClient,
        Func<IZaloBotClient, Types.Update, CancellationToken, Task> updateHandler,
        Func<IZaloBotClient, Exception, HandleErrorSource, CancellationToken, Task> errorHandler,
        ReceiverOptions? receiverOptions = default, CancellationToken cancellationToken = default)
        => StartReceiving(botClient, new DefaultUpdateHandler(updateHandler, errorHandler), receiverOptions, cancellationToken);

    /// <summary>Starts receiving updates on the ThreadPool, invoking the handler for each.
    /// <para>This method does not block.</para></summary>
    /// <param name="botClient">The <see cref="IZaloBotClient"/> used for making getUpdates calls</param>
    /// <param name="updateHandler">Delegate used for processing updates</param>
    /// <param name="errorHandler">Delegate used for processing polling errors</param>
    /// <param name="receiverOptions">Options used to configure getUpdates requests</param>
    /// <param name="cancellationToken">The cancellation token with which you can stop receiving</param>
    public static void StartReceiving(this IZaloBotClient botClient,
        Func<IZaloBotClient, Types.Update, CancellationToken, Task> updateHandler,
        Func<IZaloBotClient, Exception, CancellationToken, Task> errorHandler,
        ReceiverOptions? receiverOptions = default, CancellationToken cancellationToken = default)
        => StartReceiving(botClient, new DefaultUpdateHandler(updateHandler, errorHandler), receiverOptions, cancellationToken);

    /// <summary>Starts receiving updates on the ThreadPool, invoking the handler for each.
    /// <para>This method does not block.</para></summary>
    /// <param name="botClient">The <see cref="IZaloBotClient"/> used for making getUpdates calls</param>
    /// <param name="updateHandler">Action invoked for each update</param>
    /// <param name="errorHandler">Action invoked for each polling error</param>
    /// <param name="receiverOptions">Options used to configure getUpdates requests</param>
    /// <param name="cancellationToken">The cancellation token with which you can stop receiving</param>
    public static void StartReceiving(this IZaloBotClient botClient,
        Action<IZaloBotClient, Types.Update, CancellationToken> updateHandler,
        Action<IZaloBotClient, Exception, CancellationToken> errorHandler,
        ReceiverOptions? receiverOptions = default, CancellationToken cancellationToken = default)
        => StartReceiving(botClient, new DefaultUpdateHandler(
                (bot, update, token) => { updateHandler(bot, update, token); return Task.CompletedTask; },
                (bot, exception, _, token) => { errorHandler(bot, exception, token); return Task.CompletedTask; }),
            receiverOptions, cancellationToken);

    /// <summary>Wait for incoming updates, invoking <see cref="IUpdateHandler.HandleUpdateAsync"/> for each.
    /// <para>This method will block if awaited. It runs a polling loop, calling <c>getUpdates</c> then your handler for each update.</para></summary>
    /// <typeparam name="TUpdateHandler">The <see cref="IUpdateHandler"/> used for processing updates</typeparam>
    /// <param name="botClient">The <see cref="IZaloBotClient"/> used for making getUpdates calls</param>
    /// <param name="receiverOptions">Options used to configure getUpdates requests</param>
    /// <param name="cancellationToken">The cancellation token with which you can stop receiving</param>
    /// <returns>A <see cref="Task"/> that will be completed when cancellation is requested through <paramref name="cancellationToken"/></returns>
    public static async Task ReceiveAsync<TUpdateHandler>(this IZaloBotClient botClient, ReceiverOptions? receiverOptions = default,
        CancellationToken cancellationToken = default) where TUpdateHandler : IUpdateHandler, new()
        => await ReceiveAsync(botClient, new TUpdateHandler(), receiverOptions, cancellationToken).ConfigureAwait(false);

    /// <summary>Wait for incoming updates, invoking the handler for each.
    /// <para>This method will block if awaited — vòng lặp getUpdates + handler chạy tới khi cancel.</para></summary>
    /// <param name="botClient">The <see cref="IZaloBotClient"/> used for making getUpdates calls</param>
    /// <param name="updateHandler">Delegate used for processing updates</param>
    /// <param name="errorHandler">Delegate used for processing polling errors (có kèm nguồn lỗi)</param>
    /// <param name="receiverOptions">Options used to configure getUpdates requests</param>
    /// <param name="cancellationToken">The cancellation token with which you can stop receiving</param>
    public static async Task ReceiveAsync(this IZaloBotClient botClient,
        Func<IZaloBotClient, Types.Update, CancellationToken, Task> updateHandler,
        Func<IZaloBotClient, Exception, HandleErrorSource, CancellationToken, Task> errorHandler,
        ReceiverOptions? receiverOptions = default, CancellationToken cancellationToken = default)
        => await ReceiveAsync(botClient, new DefaultUpdateHandler(updateHandler, errorHandler), receiverOptions, cancellationToken).ConfigureAwait(false);

    /// <summary>Wait for incoming updates, invoking the handler for each. This method will block if awaited.</summary>
    /// <param name="botClient">The <see cref="IZaloBotClient"/> used for making getUpdates calls</param>
    /// <param name="updateHandler">Delegate used for processing updates</param>
    /// <param name="errorHandler">Delegate used for processing polling errors</param>
    /// <param name="receiverOptions">Options used to configure getUpdates requests</param>
    /// <param name="cancellationToken">The cancellation token with which you can stop receiving</param>
    public static async Task ReceiveAsync(this IZaloBotClient botClient,
        Func<IZaloBotClient, Types.Update, CancellationToken, Task> updateHandler,
        Func<IZaloBotClient, Exception, CancellationToken, Task> errorHandler,
        ReceiverOptions? receiverOptions = default, CancellationToken cancellationToken = default)
        => await ReceiveAsync(botClient, new DefaultUpdateHandler(updateHandler, errorHandler), receiverOptions, cancellationToken).ConfigureAwait(false);

    /// <summary>Wait for incoming updates, invoking the handler for each. This method will block if awaited.</summary>
    /// <param name="botClient">The <see cref="IZaloBotClient"/> used for making getUpdates calls</param>
    /// <param name="updateHandler">Action invoked for each update</param>
    /// <param name="errorHandler">Action invoked for each polling error</param>
    /// <param name="receiverOptions">Options used to configure getUpdates requests</param>
    /// <param name="cancellationToken">The cancellation token with which you can stop receiving</param>
    public static async Task ReceiveAsync(this IZaloBotClient botClient,
        Action<IZaloBotClient, Types.Update, CancellationToken> updateHandler,
        Action<IZaloBotClient, Exception, CancellationToken> errorHandler,
        ReceiverOptions? receiverOptions = default, CancellationToken cancellationToken = default)
        => await ReceiveAsync(botClient, new DefaultUpdateHandler(
                (bot, update, token) => { updateHandler(bot, update, token); return Task.CompletedTask; },
                (bot, exception, _, token) => { errorHandler(bot, exception, token); return Task.CompletedTask; }),
            receiverOptions, cancellationToken).ConfigureAwait(false);

    /// <summary>Wait for incoming updates, invoking <see cref="IUpdateHandler.HandleUpdateAsync"/> for each.
    /// <para>This method will block if awaited. Polling loop: <c>getUpdates</c> (long-poll per
    /// <see cref="ReceiverOptions.TimeoutSeconds"/>) → dispatch each update → advance offset =
    /// <see cref="Update.Id"/> + 1. Errors from <c>getUpdates</c> or the handler are routed to the error handler
    /// and the loop continues; <see cref="OperationCanceledException"/> stops the loop.</para></summary>
    /// <param name="botClient">The <see cref="IZaloBotClient"/> used for making getUpdates calls</param>
    /// <param name="updateHandler">The <see cref="IUpdateHandler"/> used for processing updates</param>
    /// <param name="receiverOptions">Options used to configure getUpdates requests</param>
    /// <param name="cancellationToken">The cancellation token with which you can stop receiving</param>
    public static async Task ReceiveAsync(this IZaloBotClient botClient, IUpdateHandler updateHandler, ReceiverOptions? receiverOptions = default,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(botClient);
        ArgumentNullException.ThrowIfNull(updateHandler);

        var limit = receiverOptions?.Limit ?? 100;
        var messageOffset = receiverOptions?.Offset ?? 0;
        var timeoutSeconds = Math.Max(0, receiverOptions?.TimeoutSeconds ?? 25);
        var emptyUpdates = Array.Empty<Types.Update>();

        if (receiverOptions?.DropPendingUpdates is true)
        {
            try
            {
                var pending = await botClient.GetUpdates(messageOffset, timeoutSeconds: 0, limit: 100, cancellationToken).ConfigureAwait(false);
                messageOffset = pending.Length == 0 ? messageOffset : pending[^1].Id + 1;
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }

        var request = new GetUpdatesRequest
        {
            Limit = limit,
            Offset = messageOffset,
            Timeout = timeoutSeconds > 0 ? timeoutSeconds : null,
        };

        while (!cancellationToken.IsCancellationRequested)
        {
            var updates = emptyUpdates;
            try
            {
                updates = await botClient.SendRequest(request, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                try
                {
                    await updateHandler.HandleErrorAsync(botClient, exception, HandleErrorSource.PollingError, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }

            foreach (var update in updates)
            {
                try
                {
                    request.Offset = update.Id + 1;
                    await updateHandler.HandleUpdateAsync(botClient, update, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception ex)
                {
                    try
                    {
                        await updateHandler.HandleErrorAsync(botClient, ex, HandleErrorSource.HandleUpdateError, cancellationToken).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        // ignored
                    }
                }
            }
        }
    }
}
