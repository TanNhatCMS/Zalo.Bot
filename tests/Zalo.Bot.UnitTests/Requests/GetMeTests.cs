namespace Zalo.Bot.UnitTests.Requests;

public class GetMeTests : ZaloBotClientTestBase
{
    private const string StandardGetMeResponse =
        """{"ok":true,"result":{"id":"1501641810090548646","account_name":"bot.OodbOvGw","account_type":"BASIC","can_join_groups":true,"display_name":"Bot PNH Note"}}""";

    [Fact]
    public async Task Should_MapAllFiveFields_When_GetMeReturnsStandardJson()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(StandardGetMeResponse);
        var client = CreateClient(handler);

        var me = await client.GetMe();

        Assert.Equal("1501641810090548646", me.Id);
        Assert.Equal("bot.OodbOvGw", me.AccountName);
        Assert.Equal("BASIC", me.AccountType);
        Assert.True(me.CanJoinGroups);
        Assert.Equal("Bot PNH Note", me.DisplayName);
    }

    [Fact]
    public async Task Should_DefaultMissingFields_When_GetMeReturnsPartialJson()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":true,"result":{"id":"42"}}""");
        var client = CreateClient(handler);

        var me = await client.GetMe();

        Assert.Equal("42", me.Id);
        Assert.Null(me.AccountName);
        Assert.Null(me.AccountType);
        Assert.Null(me.CanJoinGroups);
        Assert.Null(me.DisplayName);
    }

    [Fact]
    public async Task Should_SendGetToBotPath_When_GetMeCalled()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(StandardGetMeResponse);
        var client = CreateClient(handler);

        await client.GetMe();

        Assert.Equal(1, handler.RequestCount);
        Assert.Equal($"{BotUrl}/getMe", handler.RequestUrls[0]);
        Assert.Equal(HttpMethod.Get, handler.Requests[0].Method); // docs/call-api: GET cho API đọc
        Assert.Equal(string.Empty, handler.RequestBodies[0]); // parameterless request has no body
    }

    [Fact]
    public async Task Should_ThrowTokenException_When_PlatformReturns401()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":false,"error_code":401,"description":"Access token invalid or expired"}""");
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<ZaloBotTokenException>(() => client.GetMe());

        Assert.Equal(401, exception.ErrorCode);
        Assert.Equal(ZaloErrorCategory.Token, exception.Category);
        Assert.Contains("Access token invalid or expired", exception.Message);
    }

    [Fact]
    public async Task Should_NotContainToken_When_TokenExceptionThrown()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson($$"""{"ok":false,"error_code":401,"description":"Invalid token for {{AccessToken}}"}""");
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<ZaloBotTokenException>(() => client.GetMe());

        Assert.DoesNotContain(AccessToken, exception.Message);
        Assert.DoesNotContain(AccessToken, exception.ToString());
    }

    [Fact]
    public async Task TestApi_ShouldReturnTrue_When_GetMeSucceeds()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(StandardGetMeResponse);
        var client = CreateClient(handler);

        var valid = await client.TestApi();

        Assert.True(valid);
        Assert.Equal($"{BotUrl}/getMe", handler.RequestUrls[0]);
    }

    [Fact]
    public async Task TestApi_ShouldReturnFalse_When_PlatformReturns401()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":false,"error_code":401,"description":"Access token invalid or expired"}""");
        var client = CreateClient(handler);

        var valid = await client.TestApi();

        Assert.False(valid);
    }

    [Fact]
    public async Task TestApi_ShouldThrow_When_PlatformReturnsOtherError()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":false,"error_code":400,"description":"bad request"}""");
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<ApiRequestException>(() => client.TestApi());

        Assert.Equal(400, exception.ErrorCode);
    }
}
