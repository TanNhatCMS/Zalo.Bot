using System.Net;

namespace Zalo.Bot.UnitTests;

public class BotIdTests : ZaloBotClientTestBase
{
    [Theory]
    [InlineData("12345689:abc-xyz", 12345689L)]
    [InlineData("1501641810090548646:SECRET-TOKEN", 1501641810090548646L)]
    [InlineData("9:jdsaghdfilghdfiugherh", 9L)]
    [InlineData("0:foo", 0L)]
    [InlineData("5:", 5L)]
    public void Should_Parse_Bot_Id_When_Numeric_Prefix_Present(string token, long expectedId)
    {
        ZaloBotClientOptions options = new(token);
        using HttpClient httpClient = new(new FakeHttpMessageHandler());
        ZaloBotClient client = new(options, httpClient);

        Assert.Equal(expectedId, options.BotId);
        Assert.Equal(expectedId, client.BotId);
    }

    [Theory]
    [InlineData("token")]
    [InlineData("abc:xyz")]
    [InlineData(":abc")]
    [InlineData("-123:foo")]
    [InlineData("123")]
    public void Should_Return_Null_Bot_Id_When_Token_Has_No_Valid_Numeric_Prefix(string token)
    {
        ZaloBotClientOptions options = new(token);
        using HttpClient httpClient = new(new FakeHttpMessageHandler());
        ZaloBotClient client = new(options, httpClient);

        Assert.Null(options.BotId);
        Assert.Null(client.BotId);
    }

    [Fact]
    public void Should_Throw_On_Null_Token()
    {
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
            () => new ZaloBotClient(accessToken: null!)
        );
        Assert.Equal("token", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_Throw_On_Empty_Or_Whitespace_Token(string invalidToken)
    {
        Assert.Throws<ArgumentException>(() => new ZaloBotClientOptions(invalidToken));
        Assert.Throws<ArgumentException>(() => new ZaloBotClient(invalidToken));
    }

    [Fact]
    public void Should_Throw_On_Null_Options()
    {
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
            () => new ZaloBotClient(options: null!)
        );
        Assert.Equal("options", exception.ParamName);
    }

    [Fact]
    public void Client_Should_Expose_Token_And_Round_Up_Adjustable_Timeout()
    {
        ZaloBotClient client = CreateClient(new FakeHttpMessageHandler());

        Assert.Equal(AccessToken, client.Token);
        client.Timeout = TimeSpan.FromSeconds(12.2);
        Assert.Equal(TimeSpan.FromSeconds(13), client.Timeout);
    }

    [Fact]
    public void Client_Should_Take_Token_From_Argument_And_Policy_From_Template()
    {
        ZaloBotClientOptions template = new("ignored-token", "http://other.local")
        {
            TimeoutSeconds = 77,
            RetryMaxAttempts = 5,
        };

        using HttpClient http1 = new(new FakeHttpMessageHandler());
        using HttpClient http2 = new(new FakeHttpMessageHandler());
        ZaloBotClient fromTemplate = new("123:real-token", template, http1);
        ZaloBotClient plain = new("another-token", httpClient: http2);

        Assert.Equal("123:real-token", fromTemplate.Token);
        Assert.Equal(123L, fromTemplate.BotId);
        Assert.True(fromTemplate.LocalBotServer);
        Assert.Equal(TimeSpan.FromSeconds(77), fromTemplate.Timeout);
        Assert.Equal("another-token", plain.Token);
        Assert.Null(plain.BotId);
        Assert.False(plain.LocalBotServer);
    }

    [Fact]
    public async Task Client_Should_Expose_GlobalCancelToken_And_Cancel_Requests()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueDelayed(TimeSpan.FromSeconds(30), """{"ok":true,"result":{"id":"1"}}""");
        using CancellationTokenSource globalCts = new();
        using HttpClient httpClient = new(handler);
        ZaloBotClient client = new(new ZaloBotClientOptions(AccessToken, "http://test.local"), httpClient, globalCts.Token);

        Assert.Equal(globalCts.Token, client.GlobalCancelToken);

        await globalCts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GetMe());
    }

    [Fact]
    public async Task TestApi_Should_Return_True_When_GetMe_Succeeds()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson("""{"ok":true,"result":{"id":"42"}}""");
        ZaloBotClient client = CreateClient(handler);

        bool ok = await client.TestApi();

        Assert.True(ok);
        Assert.Equal($"{BotUrl}/getMe", handler.RequestUrls[0]);
    }

    [Fact]
    public async Task TestApi_Should_Return_False_When_Unauthorized()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson("""{"ok":false,"error_code":401,"description":"Unauthorized"}""", HttpStatusCode.Unauthorized);
        ZaloBotClient client = CreateClient(handler);

        bool ok = await client.TestApi();

        Assert.False(ok);
    }

    [Fact]
    public async Task TestApi_Should_Throw_On_Other_Api_Errors()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson("""{"ok":false,"error_code":400,"description":"Bad request"}""", HttpStatusCode.BadRequest);
        ZaloBotClient client = CreateClient(handler);

        ApiRequestException ex = await Assert.ThrowsAsync<ApiRequestException>(() => client.TestApi());

        Assert.Equal(400, ex.ErrorCode);
    }
}
