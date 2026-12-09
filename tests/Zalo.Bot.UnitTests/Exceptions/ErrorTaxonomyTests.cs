namespace Zalo.Bot.UnitTests.Exceptions;

public class ErrorTaxonomyTests : ZaloBotClientTestBase
{
    private static readonly byte[] SamplePayload = [1, 2];

    [Theory]
    [InlineData(ZaloErrorCode.BadRequest, ZaloErrorCategory.NonRetryable)]
    [InlineData(ZaloErrorCode.Unauthorized, ZaloErrorCategory.Token)]
    [InlineData(ZaloErrorCode.InternalServerError, ZaloErrorCategory.ServerRetry)]
    [InlineData(ZaloErrorCode.NotFound, ZaloErrorCategory.NonRetryable)]
    [InlineData(ZaloErrorCode.RequestTimeout, ZaloErrorCategory.Retryable)]
    [InlineData(ZaloErrorCode.InvalidChatId, ZaloErrorCategory.NonRetryable)]
    [InlineData(ZaloErrorCode.CannotMessageUser, ZaloErrorCategory.NonRetryable)]
    [InlineData(ZaloErrorCode.ProhibitedContent, ZaloErrorCategory.NonRetryable)]
    [InlineData(ZaloErrorCode.InvalidPhoto, ZaloErrorCategory.NonRetryable)]
    [InlineData(ZaloErrorCode.InvalidSticker, ZaloErrorCategory.NonRetryable)]
    [InlineData(ZaloErrorCode.TestWebhookLimitExceeded, ZaloErrorCategory.NonRetryable)]
    [InlineData(ZaloErrorCode.InvalidVoice, ZaloErrorCategory.NonRetryable)]
    [InlineData(ZaloErrorCode.QuotaExceeded, ZaloErrorCategory.Retryable)]
    [InlineData(ZaloErrorCode.InvalidFileUrl, ZaloErrorCategory.NonRetryable)]
    [InlineData(ZaloErrorCode.UnsupportedFileFormat, ZaloErrorCategory.NonRetryable)]
    [InlineData(ZaloErrorCode.FileSizeExceeded, ZaloErrorCategory.NonRetryable)]
    [InlineData(ZaloErrorCode.ServiceUnavailable, ZaloErrorCategory.Retryable)]
    public async Task Should_MapOfficialCodeToCategory_When_PlatformReturnsError(int errorCode, ZaloErrorCategory expectedCategory)
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson($$"""{"ok":false,"error_code":{{errorCode}},"description":"boom {{errorCode}}"}""");
        // single attempt — this test asserts classification, retry behavior is covered below
        var client = CreateClient(handler, options => options.RetryMaxAttempts = 1);

        var exception = await Assert.ThrowsAnyAsync<ApiRequestException>(() => client.GetMe());

        Assert.Equal(expectedCategory, exception.Category);
        Assert.Equal(errorCode, exception.ErrorCode);
        Assert.Contains($"boom {errorCode}", exception.Message);
    }

    [Fact]
    public async Task Should_ThrowTokenException_When_ErrorCodeIs401()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":false,"error_code":401,"description":"token expired"}""");
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<ZaloBotTokenException>(() => client.GetMe());

        Assert.Equal(ZaloErrorCategory.Token, exception.Category);
        Assert.Equal("token expired", exception.Message);
    }

    [Fact]
    public async Task Should_ThrowUnknownCategory_When_OkFalseWithoutErrorCode()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":false,"description":"something went wrong"}""");
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAnyAsync<ApiRequestException>(() => client.GetMe());

        Assert.Equal(ZaloErrorCategory.Unknown, exception.Category);
        Assert.Equal(0, exception.ErrorCode);
        Assert.Equal("something went wrong", exception.Message);
    }

    [Fact]
    public async Task Should_DefaultDescription_When_OkFalseWithoutDescription()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":false}""");
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAnyAsync<ApiRequestException>(() => client.GetMe());

        Assert.Equal(ZaloErrorCategory.Unknown, exception.Category);
        Assert.NotEmpty(exception.Message);
    }

    [Fact]
    public async Task Should_SucceedOnThirdAttempt_When_429TwiceThenOk()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":false,"error_code":429,"description":"quota exceeded"}""");
        handler.EnqueueJson("""{"ok":false,"error_code":429,"description":"quota exceeded"}""");
        handler.EnqueueJson("""{"ok":true,"result":{"id":"1"}}""");
        var client = CreateClient(handler);

        var me = await client.GetMe();

        Assert.Equal("1", me.Id);
        Assert.Equal(3, handler.RequestCount);
    }

    [Fact]
    public async Task Should_ThrowRetryableExhausted_When_429OnEveryAttempt()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":false,"error_code":429,"description":"quota 1"}""");
        handler.EnqueueJson("""{"ok":false,"error_code":429,"description":"quota 2"}""");
        handler.EnqueueJson("""{"ok":false,"error_code":429,"description":"quota 3"}""");
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<ZaloBotRetryableException>(() => client.GetMe());

        Assert.Equal(3, handler.RequestCount); // RetryMaxAttempts total attempts
        Assert.Equal(429, exception.ErrorCode);
        Assert.Equal(ZaloErrorCategory.Retryable, exception.Category);
        Assert.Equal("quota 3", exception.Message); // last attempt's description
    }

    [Fact]
    public async Task Should_RespectConfiguredMaxAttempts_When_429Always()
    {
        var handler = new FakeHttpMessageHandler();
        for (var i = 0; i < 5; i++)
        {
            handler.EnqueueJson("""{"ok":false,"error_code":429,"description":"quota"}""");
        }

        var client = CreateClient(handler, options => options.RetryMaxAttempts = 5);

        await Assert.ThrowsAsync<ZaloBotRetryableException>(() => client.GetMe());

        Assert.Equal(5, handler.RequestCount);
    }

    [Fact]
    public async Task Should_RetryExactlyOnce_When_403()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":false,"error_code":403,"description":"internal error 1"}""");
        handler.EnqueueJson("""{"ok":false,"error_code":403,"description":"internal error 2"}""");
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAnyAsync<ApiRequestException>(() => client.GetMe());

        Assert.Equal(2, handler.RequestCount); // initial attempt + exactly 1 retry
        Assert.Equal(403, exception.ErrorCode);
        Assert.Equal(ZaloErrorCategory.ServerRetry, exception.Category);
        Assert.Equal("internal error 2", exception.Message);
    }

    [Fact]
    public async Task Should_SucceedOnSubsequentAttempt_When_503ThenOk()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":false,"error_code":503,"description":"maintenance"}""");
        handler.EnqueueJson("""{"ok":true,"result":{"id":"1"}}""");
        var client = CreateClient(handler);

        var me = await client.GetMe();

        Assert.Equal("1", me.Id);
        Assert.Equal(2, handler.RequestCount);
    }

    [Fact]
    public async Task Should_ThrowRetryableExhausted_When_503OnEveryAttempt()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":false,"error_code":503,"description":"maintenance 1"}""");
        handler.EnqueueJson("""{"ok":false,"error_code":503,"description":"maintenance 2"}""");
        handler.EnqueueJson("""{"ok":false,"error_code":503,"description":"maintenance 3"}""");
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<ZaloBotRetryableException>(() => client.GetMe());

        Assert.Equal(3, handler.RequestCount);
        Assert.Equal(503, exception.ErrorCode);
        Assert.Equal(ZaloErrorCategory.Retryable, exception.Category);
        Assert.Equal("maintenance 3", exception.Message);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(404)]
    [InlineData(410)]
    [InlineData(422)]
    [InlineData(423)]
    [InlineData(424)]
    [InlineData(425)]
    [InlineData(426)]
    [InlineData(428)]
    [InlineData(431)]
    [InlineData(432)]
    [InlineData(433)]
    public async Task Should_MakeSingleRequest_When_NonRetryableError(int errorCode)
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson($$"""{"ok":false,"error_code":{{errorCode}},"description":"nope"}""");
        var client = CreateClient(handler);

        await Assert.ThrowsAsync<ApiRequestException>(() => client.GetMe());

        Assert.Equal(1, handler.RequestCount);
    }

    [Fact]
    public async Task Should_MakeSingleRequest_When_401()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":false,"error_code":401,"description":"token expired"}""");
        var client = CreateClient(handler);

        await Assert.ThrowsAsync<ZaloBotTokenException>(() => client.GetMe());

        Assert.Equal(1, handler.RequestCount);
    }

    [Fact]
    public async Task Should_NoRetryServerCategory_When_MaxAttemptsIsOne()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":false,"error_code":403,"description":"internal"}""");
        var client = CreateClient(handler, options => options.RetryMaxAttempts = 1);

        await Assert.ThrowsAsync<ApiRequestException>(() => client.GetMe());

        Assert.Equal(1, handler.RequestCount);
    }

    [Fact]
    public async Task Should_ThrowNetworkException_When_HandlerThrowsHttpRequestException()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueThrow(new HttpRequestException("No connection could be made"));
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<ZaloBotNetworkException>(() => client.GetMe());

        Assert.Equal(ZaloErrorCategory.Network, exception.Category);
        Assert.Equal(1, handler.RequestCount); // network errors are never auto-retried
        Assert.Contains("No connection could be made", exception.Message);
    }

    [Fact]
    public async Task Should_ThrowNetworkException_When_RequestTimesOut()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueDelayed(TimeSpan.FromSeconds(5), """{"ok":true,"result":{"id":"1"}}""");
        var client = CreateClient(handler, options => options.TimeoutSeconds = 1);

        var exception = await Assert.ThrowsAsync<ZaloBotNetworkException>(() => client.GetMe());

        Assert.Equal(ZaloErrorCategory.Network, exception.Category);
        Assert.DoesNotContain(AccessToken, exception.Message);
    }

    [Fact]
    public async Task Should_ThrowInvalidJson_When_BodyIsNotJson()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("<html>502 Bad Gateway</html>");
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<InvalidJsonException>(() => client.GetMe());

        Assert.Equal(ZaloErrorCategory.Parse, exception.Category);
        Assert.NotNull(exception.BodyExcerpt);
    }

    [Fact]
    public async Task Should_TruncateBodyExcerpt_When_BodyIsVeryLong()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(new string('x', 5000));
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<InvalidJsonException>(() => client.GetMe());

        Assert.NotNull(exception.BodyExcerpt);
        Assert.True(exception.BodyExcerpt.Length <= 201); // 200 chars + ellipsis marker
        Assert.True(exception.Message.Length < 500);
    }

    [Fact]
    public async Task Should_NotContainToken_When_NetworkErrorMessageContainsToken()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueThrow(new HttpRequestException($"connection refused for {AccessToken} at /bot/..."));
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<ZaloBotNetworkException>(() => client.GetMe());

        Assert.DoesNotContain(AccessToken, exception.Message);
        Assert.Contains("***", exception.Message);
        Assert.DoesNotContain(AccessToken, exception.ToString());
    }

    [Fact]
    public async Task Should_NotContainTokenInExcerpt_When_InvalidJsonBodyContainsToken()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson($"not-json-at-all {AccessToken} trailing garbage {new string('y', 400)}");
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<InvalidJsonException>(() => client.GetMe());

        Assert.DoesNotContain(AccessToken, exception.Message);
        Assert.NotNull(exception.BodyExcerpt);
        Assert.DoesNotContain(AccessToken, exception.BodyExcerpt);
        Assert.DoesNotContain(AccessToken, exception.ToString());
    }

    [Fact]
    public void Should_ComputeExponentialBackoff_When_RetryNumberIncreases()
    {
        var options = new ZaloBotClientOptions(AccessToken);

        Assert.Equal(TimeSpan.FromSeconds(2), options.GetRetryDelay(1));
        Assert.Equal(TimeSpan.FromSeconds(4), options.GetRetryDelay(2));
        Assert.Equal(TimeSpan.FromSeconds(8), options.GetRetryDelay(3));
    }

    [Fact]
    public void Should_UseConfiguredBackoff_When_OptionsCustomized()
    {
        var options = new ZaloBotClientOptions(AccessToken)
        {
            RetryBaseBackoffSeconds = 3,
            RetryBackoffMultiplier = 3.0,
        };

        Assert.Equal(TimeSpan.FromSeconds(3), options.GetRetryDelay(1));
        Assert.Equal(TimeSpan.FromSeconds(9), options.GetRetryDelay(2));
    }

    [Fact]
    public async Task Should_NotContainTokenInAnyExceptionPath_When_AllMethodsFailWith401()
    {
        var methods = new List<Func<IZaloBotClient, Task>>
        {
            client => client.GetMe(),
            client => client.GetUpdates(),
            client => client.SendMessage("123", "hi"),
            client => client.SendPhoto("123", "u"),
            client => client.SendPhoto("123", InputFile.FromBytes(SamplePayload, "p.jpg")),
            client => client.SendSticker("123", "s"),
            client => client.SendVoice("123", "v"),
            client => client.SendVoice("123", InputFile.FromBytes(SamplePayload, "v.aac")),
            client => client.SendFile("123", "https://example.com/doc.pdf"),
            client => client.SendFile("123", InputFile.FromBytes(SamplePayload, "doc.pdf")),
            client => client.SendChatAction("123", ChatAction.Typing),
            client => client.SetWebhook("https://app/hook", "s3cret-t0ken"),
            client => client.TestWebhook(),
            client => client.DeleteWebhook(),
            client => client.GetWebhookInfo(),
        };

        foreach (var method in methods)
        {
            var handler = new FakeHttpMessageHandler();
            handler.EnqueueJson($$"""{"ok":false,"error_code":401,"description":"deny {{AccessToken}}"}""");
            var client = CreateClient(handler);

            var exception = await Assert.ThrowsAsync<ZaloBotTokenException>(() => method(client));

            Assert.DoesNotContain(AccessToken, exception.Message);
            Assert.DoesNotContain(AccessToken, exception.ToString());
        }
    }

    [Fact]
    public async Task Should_UseCustomExceptionsParser_When_ConfiguredOnClient()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson($$"""{"ok":false,"error_code":400,"description":"bad {{AccessToken}}"}""");
        IZaloBotClient client = CreateClient(handler);
        var parser = new CustomExceptionParser();
        client.ExceptionsParser = parser;

        var exception = await Assert.ThrowsAsync<CustomApiException>(() => client.GetMe());

        Assert.NotNull(parser.LastResponse);
        Assert.False(parser.LastResponse.Ok);
        Assert.Equal(400, parser.LastResponse.ErrorCode);
        Assert.DoesNotContain(AccessToken, parser.LastResponse.Description ?? string.Empty);
        Assert.Equal(400, exception.ErrorCode);
        Assert.StartsWith("custom:", exception.Message);
        Assert.DoesNotContain(AccessToken, exception.Message);
    }

    private sealed class CustomApiException(string? description, int errorCode) : ApiRequestException(description, errorCode);

    private sealed class CustomExceptionParser : IExceptionParser
    {
        public ApiResponse? LastResponse { get; private set; }

        public ApiRequestException Parse(ApiResponse apiResponse)
        {
            LastResponse = apiResponse;
            return new CustomApiException($"custom:{apiResponse.Description}", apiResponse.ErrorCode);
        }
    }
}
