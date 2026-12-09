using Xunit.Abstractions;
using Xunit.Sdk;
using Zalo.Bot.Args;

namespace Zalo.Bot.Tests.Integ.Framework;

public sealed class TestsFixture : IDisposable
{
    private readonly IMessageSink _diagnosticMessageSink;
    private readonly ConfigurationProvider _configurationProvider;

    public TestConfiguration Configuration => _configurationProvider.Configuration;

    public bool IsInitialized { get; private set; }

    public IZaloBotClient BotClient { get; private set; } = default!;

    public User BotUser { get; private set; } = default!;

    public UpdateReceiver UpdateReceiver { get; private set; } = default!;

    public ChatId TestChatId { get; private set; } = default!;

    public ChatId? GroupChatId { get; private set; }

    public RunSummary RunSummary { get; } = new();

    public static TestsFixture Instance { get; private set; } = default!;

    public TestsFixture(IMessageSink diagnosticMessageSink)
    {
        _diagnosticMessageSink = diagnosticMessageSink;
        _configurationProvider = new();
        Instance = this;

        if (Configuration.HasApiToken)
        {
            InitAsync().GetAwaiter().GetResult();
            IsInitialized = true;
        }
    }

    public void Dispose()
    {
        if (!IsInitialized)
        {
            return;
        }

        WithTimeoutAsync(async token =>
        {
            await UpdateReceiver.DiscardNewUpdatesAsync(token);
            int passed = RunSummary.Total - RunSummary.Skipped - RunSummary.Failed;

            await BotClient.SendMessage(
                chatId: TestChatId,
                text: $"""
                       Test execution is finished.
                       Total: {RunSummary.Total} tests
                       ✅ `{passed} passed`
                       ⚠ `{RunSummary.Skipped} skipped`
                       ❎ `{RunSummary.Failed} failed`
                       """,
                parseMode: "markdown",
                cancellationToken: token
            );
        }).GetAwaiter().GetResult();
    }

    public Task<Message> SendTestInstructionsAsync(string instructions, ChatId? chatId = default)
        => WithTimeoutAsync(token => BotClient.SendMessage(
            chatId: chatId ?? TestChatId,
            text: $"👉 **Instructions:**\n{instructions}",
            parseMode: "markdown",
            cancellationToken: token
        ));

    public Task<Message> SendTestCaseNotificationAsync(string testCase)
        => SendNotificationToChatAsync(isForCollection: false, name: testCase);

    public Task<Message> SendTestCollectionNotificationAsync(
        string collectionName,
        string? instructions = default,
        ChatId? chatId = default)
        => WithTimeoutAsync(token => SendNotificationToChatAsync(
            isForCollection: true,
            name: collectionName,
            instructions: instructions,
            chatId: chatId,
            cancellationToken: token
        ));

    internal IZaloBotClient CreateClient(TestConfiguration configuration, CancellationToken ct = default)
        => new RetryZaloBotClient(configuration, _diagnosticMessageSink, ct);

    private async Task InitAsync()
    {
        BotClient = CreateClient(Configuration);

        await WithTimeoutAsync(async token =>
        {
            BotUser = await BotClient.GetMe(token);
            await BotClient.DeleteWebhook(token);
        });

        UpdateReceiver = new(this, Configuration.AllowedUserIds);

        TestChatId = string.IsNullOrWhiteSpace(Configuration.TestChatId)
            ? await WaitForTesterChatIdAsync()
            : new ChatId(Configuration.TestChatId);

        if (!string.IsNullOrWhiteSpace(Configuration.GroupChatId))
        {
            GroupChatId = new ChatId(Configuration.GroupChatId);
        }

        await WithTimeoutAsync(token => BotClient.SendMessage(
            chatId: TestChatId,
            text: $"""
                  ```
                  Zalo.Bot integration test execution is starting...
                  Bot: {BotUser}
                  ```
                  """,
            parseMode: "markdown",
            cancellationToken: token
        ));

#if DEBUG
        BotClient.OnMakingApiRequest += OnMakingApiRequest;
        BotClient.OnApiResponseReceived += OnApiResponseReceived;
#endif
    }

    private async Task<ChatId> WaitForTesterChatIdAsync()
    {
        _diagnosticMessageSink.OnMessage(new Xunit.Sdk.DiagnosticMessage(
            "TestChatId is not configured. Waiting up to 2 minutes for a tester to send '/test' to the bot..."
        ));

        Update update = await UpdateReceiver.GetUpdateAsync(
            predicate: u => u.Text?.StartsWith("/test", StringComparison.OrdinalIgnoreCase) == true
                            && !string.IsNullOrWhiteSpace(u.ChatId),
            contentTypes: ContentType.Text
        );

        await UpdateReceiver.DiscardNewUpdatesAsync();
        return new ChatId(update.ChatId!);
    }

    private Task<Message> SendNotificationToChatAsync(
        bool isForCollection,
        string name,
        string? instructions = default,
        ChatId? chatId = default,
        CancellationToken cancellationToken = default)
    {
        string text = isForCollection
            ? $"💬 **Test Collection:**\n{name}"
            : $"🔹 **Test Case:**\n{name}";
        if (!string.IsNullOrWhiteSpace(instructions))
        {
            text += $"\n\n👉 **Instructions:**\n{instructions}";
        }

        return BotClient.SendMessage(
            chatId: chatId ?? TestChatId,
            text: text,
            parseMode: "markdown",
            cancellationToken: cancellationToken
        );
    }

    private static async Task<T> WithTimeoutAsync<T>(Func<CancellationToken, Task<T>> action)
    {
        using CancellationTokenSource cts = new(TimeSpan.FromSeconds(45));
        return await action(cts.Token);
    }

    private static async Task WithTimeoutAsync(Func<CancellationToken, Task> action)
    {
        using CancellationTokenSource cts = new(TimeSpan.FromSeconds(45));
        await action(cts.Token);
    }

#if DEBUG
    private static async ValueTask OnMakingApiRequest(
        IZaloBotClient botClient,
        ApiRequestEventArgs e,
        CancellationToken cancellationToken = default)
    {
        if (e.HttpRequestMessage?.Content is not null)
        {
            _ = await e.HttpRequestMessage.Content.ReadAsStringAsync(cancellationToken);
        }
    }

    private static async ValueTask OnApiResponseReceived(
        IZaloBotClient botClient,
        ApiResponseEventArgs e,
        CancellationToken cancellationToken = default)
    {
        _ = await e.ResponseMessage.Content.ReadAsStringAsync(cancellationToken);
    }
#endif
}

public class TestClass(TestsFixture fixture)
{
    public TestsFixture Fixture { get; } = fixture;
    public IZaloBotClient BotClient => Fixture.BotClient;
}
