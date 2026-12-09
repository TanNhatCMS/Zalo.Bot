using Zalo.Bot.Internal;

namespace Zalo.Bot.UnitTests.Exceptions;

/// <summary>FR-009 — access token không bao giờ xuất hiện trong thông báo lỗi hay trích đoạn body.</summary>
public class TokenSanitizerTests
{
    private const string Token = "123456:SECRET-TOKEN";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Sanitize_ReturnsNull_ForEmptyText(string? text)
    {
        Assert.Null(TokenSanitizer.Sanitize(text, Token));
    }

    [Fact]
    public void Sanitize_MasksEveryOccurrenceOfTheToken()
    {
        var result = TokenSanitizer.Sanitize($"GET /bot{Token}/getMe failed for {Token}", Token);

        Assert.Equal("GET /bot***/getMe failed for ***", result);
    }

    [Fact]
    public void Sanitize_LeavesTextUntouched_WhenTokenIsEmpty()
    {
        Assert.Equal("some body", TokenSanitizer.Sanitize("some body", string.Empty));
    }

    [Fact]
    public void Sanitize_IsCaseSensitive()
    {
        Assert.Equal("123456:secret-token", TokenSanitizer.Sanitize("123456:secret-token", Token));
    }

    [Fact]
    public void Sanitize_TruncatesLongTextToTheExcerptLimit()
    {
        var result = TokenSanitizer.Sanitize(new string('x', 500), Token)!;

        Assert.Equal(new string('x', TokenSanitizer.MaxExcerptLength) + "…", result);
    }

    [Fact]
    public void Truncate_KeepsShortTextAndCutsLongText()
    {
        Assert.Equal("abc", TokenSanitizer.Truncate("abc", 3));
        Assert.Equal("abc…", TokenSanitizer.Truncate("abcd", 3));
        Assert.Equal(string.Empty, TokenSanitizer.Truncate(string.Empty, 3));
    }

    [Fact]
    public void ContainsToken_DetectsTheToken()
    {
        Assert.True(TokenSanitizer.ContainsToken($"url={Token}", Token));
        Assert.False(TokenSanitizer.ContainsToken("clean", Token));
    }

    [Theory]
    [InlineData(null, "tok")]
    [InlineData("", "tok")]
    [InlineData("anything", "")]
    public void ContainsToken_IsFalse_ForEmptyTextOrToken(string? text, string token)
    {
        Assert.False(TokenSanitizer.ContainsToken(text, token));
    }

    [Fact]
    public void BuildSafeMessage_MasksTheTokenInMessageAndExcerpt()
    {
        var message = TokenSanitizer.BuildSafeMessage($"call to {Token} failed", Token, $"body mentions {Token}");

        Assert.Equal("call to *** failed Body excerpt: body mentions ***", message);
        Assert.DoesNotContain(Token, message);
    }

    [Fact]
    public void BuildSafeMessage_OmitsTheExcerpt_WhenThereIsNone()
    {
        Assert.Equal("plain failure", TokenSanitizer.BuildSafeMessage("plain failure", Token));
        Assert.Equal("plain failure", TokenSanitizer.BuildSafeMessage("plain failure", Token, string.Empty));
    }

    [Fact]
    public void BuildSafeMessage_FallsBackToTheMessage_WhenTheMessageIsEmpty()
    {
        Assert.Equal(string.Empty, TokenSanitizer.BuildSafeMessage(string.Empty, Token));
    }
}
