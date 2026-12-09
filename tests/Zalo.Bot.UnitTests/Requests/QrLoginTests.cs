using System.Net;

namespace Zalo.Bot.UnitTests.Requests;

/// <summary>QR login via the Zalo session service — ported from openclaw-zaloclawbot
/// (packages/plugin/src/auth/login-qr.ts). The SDK returns the login URL only; it never
/// renders a QR code and never stores credentials.</summary>
public class QrLoginTests
{
    private const string LoginJson =
        """{"ok":true,"result":{"loginUrl":"https://bot.zaloplatforms.com/login?zbsk=abc123","zbsk":"abc123"}}""";

    private const string ConfirmedJson =
        """{"ok":true,"result":{"isLogin":true,"botToken":"1501641810090548646:LOGIN-TOKEN-ab12cd34","botId":1501641810090548646,"ownerId":"987654321","oaId":1122334455}}""";

    private const string PendingJson = """{"ok":true,"result":{"isLogin":false}}""";

    private static ZaloBotLoginClient CreateLoginClient(FakeHttpMessageHandler handler,
        Action<ZaloBotLoginOptions>? configure = default)
    {
        var options = new ZaloBotLoginOptions("http://test.local")
        {
            PollInterval = TimeSpan.FromMilliseconds(10),
            SessionTimeout = TimeSpan.FromMilliseconds(300),
            RequestTimeout = TimeSpan.FromSeconds(5),
        };
        configure?.Invoke(options);
        return new ZaloBotLoginClient(options, new HttpClient(handler));
    }

    [Fact]
    public async Task Should_ReturnLoginUrlAndZbsk_When_RequestLoginSucceeds()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(LoginJson);
        var client = CreateLoginClient(handler);

        var session = await client.RequestLoginAsync();

        Assert.Equal("https://bot.zaloplatforms.com/login?zbsk=abc123", session.LoginUrl);
        Assert.Equal("abc123", session.Zbsk);
        Assert.Equal(1, handler.RequestCount);
        Assert.Equal("http://test.local/agent/request-login", handler.RequestUrls[0]);
        Assert.Equal(HttpMethod.Get, handler.Requests[0].Method);
    }

    [Fact]
    public async Task Should_AcceptBareObject_When_RequestLoginHasNoEnvelope()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"loginUrl":"https://example.test/qr","zbsk":"z9"}""");
        var client = CreateLoginClient(handler);

        var session = await client.RequestLoginAsync();

        Assert.Equal("https://example.test/qr", session.LoginUrl);
        Assert.Equal("z9", session.Zbsk);
    }

    [Fact]
    public async Task Should_ThrowInvalidJson_When_RequestLoginMissesZbsk()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":true,"result":{"loginUrl":"https://example.test/qr"}}""");
        var client = CreateLoginClient(handler);

        var exception = await Assert.ThrowsAsync<InvalidJsonException>(() => client.RequestLoginAsync());

        Assert.Contains("missing loginUrl or zbsk", exception.Message);
    }

    [Fact]
    public async Task Should_ThrowApiException_When_RequestLoginReturnsErrorWrapper()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":false,"error_code":400,"description":"bad request"}""", HttpStatusCode.BadRequest);
        var client = CreateLoginClient(handler);

        var exception = await Assert.ThrowsAsync<ApiRequestException>(() => client.RequestLoginAsync());

        Assert.Equal(400, exception.ErrorCode);
        Assert.Contains("bad request", exception.Message);
    }

    [Fact]
    public async Task Should_ThrowInvalidJson_When_RequestLoginReturnsNonJson()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("not json at all");
        var client = CreateLoginClient(handler);

        await Assert.ThrowsAsync<InvalidJsonException>(() => client.RequestLoginAsync());
    }

    [Fact]
    public async Task Should_ReturnConnected_When_StatusPollPendingThenConfirmed()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(PendingJson, HttpStatusCode.Accepted); // 202 = not scanned yet
        handler.EnqueueJson(PendingJson);
        handler.EnqueueJson(ConfirmedJson);
        var client = CreateLoginClient(handler);

        var result = await client.WaitForLoginAsync("abc123");

        Assert.True(result.IsConnected);
        Assert.Equal(ZaloLoginStatus.Connected, result.Status);
        Assert.Equal("1501641810090548646:LOGIN-TOKEN-ab12cd34", result.BotToken);
        Assert.Equal("1501641810090548646", result.BotId);
        Assert.Equal("987654321", result.OwnerId);
        Assert.Equal("1122334455", result.OaId);
        Assert.Equal("Login confirmed.", result.Message);
        Assert.Equal(3, handler.RequestCount);
        Assert.Equal("http://test.local/agent/get-login-status?zbsk=abc123", handler.RequestUrls[0]);
    }

    [Fact]
    public async Task Should_ReturnExpired_When_StatusReturnsHttp498()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":false,"error_code":498,"description":"session expired"}""",
            (HttpStatusCode)498);
        var client = CreateLoginClient(handler);

        var result = await client.WaitForLoginAsync("abc123");

        Assert.Equal(ZaloLoginStatus.Expired, result.Status);
        Assert.False(result.IsConnected);
        Assert.Null(result.BotToken);
        Assert.NotNull(result.Message);
        Assert.Contains("498", result.Message);
    }

    [Fact]
    public async Task Should_ReturnExpired_When_StatusBodyCarriesCode498()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":true,"result":{"code":498}}""");
        var client = CreateLoginClient(handler);

        var result = await client.WaitForLoginAsync("abc123");

        Assert.Equal(ZaloLoginStatus.Expired, result.Status);
    }

    [Fact]
    public async Task Should_ReturnTimedOut_When_NoScanWithinTimeout()
    {
        var handler = new FakeHttpMessageHandler();
        for (var i = 0; i < 50; i++)
        {
            handler.EnqueueJson(PendingJson);
        }

        var client = CreateLoginClient(handler);

        var result = await client.WaitForLoginAsync("abc123");

        Assert.Equal(ZaloLoginStatus.TimedOut, result.Status);
        Assert.False(result.IsConnected);
        Assert.Null(result.BotToken);
    }

    [Fact]
    public async Task Should_ThrowOnCancel_When_WaitIsCancelled()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueDelayed(TimeSpan.FromSeconds(5), PendingJson);
        var client = CreateLoginClient(handler);
        using var cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.WaitForLoginAsync("abc123", cancellationToken: cts.Token));
    }

    [Fact]
    public async Task Should_RetryAndConnect_When_PollHitsNetworkErrorFirst()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueThrow(new HttpRequestException("connection reset"));
        handler.EnqueueJson(ConfirmedJson);
        var client = CreateLoginClient(handler);

        var result = await client.WaitForLoginAsync("abc123");

        Assert.True(result.IsConnected);
        Assert.Equal(2, handler.RequestCount);
    }

    [Fact]
    public async Task Should_NotLeakZbsk_When_StatusErrorDescriptionEchoesIt()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":false,"error_code":400,"description":"bad zbsk abc123"}""",
            HttpStatusCode.BadRequest);
        var client = CreateLoginClient(handler);

        var exception = await Assert.ThrowsAsync<ApiRequestException>(() => client.WaitForLoginAsync("abc123"));

        Assert.DoesNotContain("abc123", exception.Message);
    }

    [Fact]
    public async Task Should_RequestFreshSession_When_LoginAsyncFirstSessionExpires()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(LoginJson);
        handler.EnqueueJson("""{"ok":false,"error_code":498,"description":"session expired"}""",
            (HttpStatusCode)498);
        handler.EnqueueJson("""{"ok":true,"result":{"loginUrl":"https://bot.zaloplatforms.com/login?zbsk=def456","zbsk":"def456"}}""");
        handler.EnqueueJson(ConfirmedJson);
        var client = CreateLoginClient(handler);
        var seenUrls = new List<string>();

        var result = await client.LoginAsync(session =>
        {
            seenUrls.Add(session.LoginUrl);
            return Task.CompletedTask;
        });

        Assert.True(result.IsConnected);
        Assert.Equal(2, seenUrls.Count);
        Assert.Contains("abc123", seenUrls[0]);
        Assert.Contains("def456", seenUrls[1]);
        Assert.Equal(4, handler.RequestCount);
    }

    [Fact]
    public async Task Should_StopAfterMaxAttempts_When_LoginAsyncKeepsExpiring()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(LoginJson);
        handler.EnqueueJson("""{"ok":false,"error_code":498,"description":"session expired"}""",
            (HttpStatusCode)498);
        var client = CreateLoginClient(handler);
        var seenUrls = new List<string>();

        var result = await client.LoginAsync(session =>
        {
            seenUrls.Add(session.LoginUrl);
            return Task.CompletedTask;
        }, maxAttempts: 1);

        Assert.Equal(ZaloLoginStatus.Expired, result.Status);
        Assert.Single(seenUrls);
    }

    [Fact]
    public void Should_RejectInvalidOptions_When_ValuesAreOutOfRange()
    {
        Assert.Throws<ArgumentException>(() => new ZaloBotLoginOptions("not a url"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ZaloBotLoginOptions { PollInterval = TimeSpan.Zero });
        Assert.Throws<ArgumentOutOfRangeException>(() => new ZaloBotLoginOptions { SessionTimeout = TimeSpan.Zero });
        Assert.Throws<ArgumentOutOfRangeException>(() => new ZaloBotLoginOptions { MaxLoginAttempts = 0 });
    }
}
