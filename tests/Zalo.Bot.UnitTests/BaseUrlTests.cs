namespace Zalo.Bot.UnitTests;

public class BaseUrlTests
{
    [Theory]
    [InlineData("http://localhost:8081", "1234:asdfg")]
    [InlineData("https://example:4433", "1234:asdfg")]
    [InlineData("https://custom.zalo.local", "1234:asdfg")]
    public void Should_Set_Custom_Base_Url_And_Mark_LocalBotServer(string baseUrl, string token)
    {
        ZaloBotClientOptions options = new(token: token, baseUrl: baseUrl);

        Assert.Equal(baseUrl, options.BaseUrl);
        Assert.Equal($"{baseUrl}/bot{token}", options.BaseRequestUrl);
        Assert.True(options.LocalBotServer);
    }

    [Fact]
    public void Should_Omit_Path_Query_And_Fragment_From_Base_Url()
    {
        ZaloBotClientOptions options = new("123:abc", "https://proxy.example.com:8443/some/path?x=1#frag");

        Assert.Equal("https://proxy.example.com:8443", options.BaseUrl);
        Assert.Equal("https://proxy.example.com:8443/bot123:abc", options.BaseRequestUrl);
        Assert.True(options.LocalBotServer);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(ZaloBotClientOptions.DefaultBaseUrl)]
    [InlineData("HTTPS://BOT-API.ZALOPLATFORMS.COM")]
    public void Should_Use_Default_Base_Url_And_Mark_Not_LocalBotServer(string? baseUrl)
    {
        ZaloBotClientOptions options = new(token: "123:abc", baseUrl: baseUrl);

        Assert.Equal(ZaloBotClientOptions.DefaultBaseUrl, options.BaseUrl, ignoreCase: true);
        Assert.False(options.LocalBotServer);
    }

    [Fact]
    public void Should_Expose_LocalBotServer_On_Client()
    {
        using HttpClient httpClient = new(new FakeHttpMessageHandler());
        ZaloBotClient officialClient = new(new ZaloBotClientOptions("123:abc"), httpClient);
        ZaloBotClient localClient = new(new ZaloBotClientOptions("123:abc", "http://localhost:8081"), httpClient);

        Assert.False(officialClient.LocalBotServer);
        Assert.True(localClient.LocalBotServer);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("không phải url")]
    [InlineData("12314")]
    [InlineData(":")]
    [InlineData("/relative/path")]
    public void Should_Throw_On_Invalid_Base_Url(string invalidBaseUrl)
    {
        ArgumentException ex = Assert.Throws<ArgumentException>(
            () => new ZaloBotClientOptions(token: "123:abc", baseUrl: invalidBaseUrl)
        );
        Assert.Equal("baseUrl", ex.ParamName);
    }
}
