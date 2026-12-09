namespace Zalo.Bot.Tests.Integ.Framework;

public enum UpdatePosition
{
    First,
    Last,
    Single,
}

public sealed class UpdateReceiver(TestsFixture fixture, IEnumerable<string>? allowedUserIds)
{
    public List<string> AllowedUserIds { get; } = allowedUserIds?.ToList() ?? [];

    public async Task DiscardNewUpdatesAsync(CancellationToken cancellationToken = default)
    {
        using CancellationTokenSource? cts = cancellationToken == default
            ? new(TimeSpan.FromSeconds(30))
            : null;
        CancellationToken token = cts?.Token ?? cancellationToken;

        await fixture.BotClient.DropPendingUpdates(token);
    }

    public async Task<Update[]> GetUpdatesAsync(
        Func<Update, bool>? predicate = default,
        long? offset = default,
        CancellationToken cancellationToken = default,
        params ContentType[] contentTypes)
    {
        using CancellationTokenSource? cts = cancellationToken == default
            ? new(TimeSpan.FromMinutes(2))
            : null;
        CancellationToken token = cts?.Token ?? cancellationToken;

        predicate ??= static _ => true;
        Update[] matchingUpdates = [];

        while (!token.IsCancellationRequested)
        {
            Update[] updates = await GetOnlyAllowedUpdatesAsync(offset, token);

            matchingUpdates = updates
                .Where(u => (contentTypes.Length == 0 || contentTypes.Contains(u.ContentType)) && predicate(u))
                .ToArray();

            if (matchingUpdates.Length > 0)
            {
                break;
            }

            offset = updates.Length > 0 ? updates[^1].Id + 1 : offset;
            await Task.Delay(TimeSpan.FromSeconds(1.5), token);
        }

        token.ThrowIfCancellationRequested();
        return matchingUpdates;
    }

    public async Task<Update> GetUpdateAsync(
        Func<Update, bool>? predicate = default,
        long? offset = default,
        UpdatePosition updatePosition = UpdatePosition.Last,
        CancellationToken cancellationToken = default,
        params ContentType[] contentTypes)
    {
        Update[] updates = await GetUpdatesAsync(
            predicate: predicate,
            offset: offset,
            cancellationToken: cancellationToken,
            contentTypes: contentTypes
        );

        return updatePosition switch
        {
            UpdatePosition.First => updates.First(),
            UpdatePosition.Last => updates.Last(),
            UpdatePosition.Single => updates.Single(),
            _ => throw new InvalidOperationException($"Unsupported update position {updatePosition}."),
        };
    }

    private async Task<Update[]> GetOnlyAllowedUpdatesAsync(long? offset, CancellationToken cancellationToken)
    {
        Update[] updates = await fixture.BotClient.GetUpdates(
            offset: offset,
            timeoutSeconds: 20,
            limit: 100,
            cancellationToken: cancellationToken
        );

        return updates.Where(IsAllowed).ToArray();
    }

    private bool IsAllowed(Update update)
    {
        if (AllowedUserIds.Count == 0 || AllowedUserIds.All(string.IsNullOrWhiteSpace))
        {
            return true;
        }

        return update.FromUserId is not null
               && AllowedUserIds.Contains(update.FromUserId, StringComparer.Ordinal);
    }
}
