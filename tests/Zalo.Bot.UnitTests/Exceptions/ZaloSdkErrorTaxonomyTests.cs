using System.Net;

namespace Zalo.Bot.UnitTests.Exceptions;

/// <summary>Bảng mã lỗi chính thức của Zalo Bot API → nhóm lỗi và loại exception.</summary>
public class ZaloSdkErrorTaxonomyTests
{
    [Theory]
    [InlineData(400, ZaloErrorCategory.NonRetryable)]
    [InlineData(401, ZaloErrorCategory.Token)]
    [InlineData(403, ZaloErrorCategory.ServerRetry)]
    [InlineData(404, ZaloErrorCategory.NonRetryable)]
    [InlineData(408, ZaloErrorCategory.Retryable)]
    [InlineData(410, ZaloErrorCategory.NonRetryable)]
    [InlineData(422, ZaloErrorCategory.NonRetryable)]
    [InlineData(423, ZaloErrorCategory.NonRetryable)]
    [InlineData(424, ZaloErrorCategory.NonRetryable)]
    [InlineData(425, ZaloErrorCategory.NonRetryable)]
    [InlineData(426, ZaloErrorCategory.NonRetryable)]
    [InlineData(428, ZaloErrorCategory.NonRetryable)]
    [InlineData(429, ZaloErrorCategory.Retryable)]
    [InlineData(431, ZaloErrorCategory.NonRetryable)]
    [InlineData(432, ZaloErrorCategory.NonRetryable)]
    [InlineData(433, ZaloErrorCategory.NonRetryable)]
    [InlineData(503, ZaloErrorCategory.Retryable)]
    [InlineData(500, ZaloErrorCategory.Unknown)]
    [InlineData(0, ZaloErrorCategory.Unknown)]
    [InlineData(-1, ZaloErrorCategory.Unknown)]
    public void CategoryOf_MapsOfficialCodes(int code, ZaloErrorCategory expected)
    {
        Assert.Equal(expected, ZaloSdkErrorTaxonomy.CategoryOf(code));
    }

    [Theory]
    [InlineData(408, true)]
    [InlineData(429, true)]
    [InlineData(503, true)]
    [InlineData(403, false)]
    [InlineData(400, false)]
    [InlineData(401, false)]
    [InlineData(426, false)]
    [InlineData(431, false)]
    [InlineData(500, false)]
    public void IsRetryable_IsTrueOnlyForTimeoutQuotaAndMaintenance(int code, bool expected)
    {
        Assert.Equal(expected, ZaloSdkErrorTaxonomy.IsRetryable(code));
    }

    [Theory]
    [InlineData(403, true)]
    [InlineData(408, false)]
    [InlineData(429, false)]
    [InlineData(503, false)]
    [InlineData(404, false)]
    public void IsServerRetry_IsTrueOnlyFor403(int code, bool expected)
    {
        Assert.Equal(expected, ZaloSdkErrorTaxonomy.IsServerRetry(code));
    }

    [Fact]
    public void CreateException_BuildsATokenException_For401()
    {
        var exception = ZaloSdkErrorTaxonomy.CreateException(401, "token expired");

        Assert.IsType<ZaloBotTokenException>(exception);
        Assert.Equal(401, exception.ErrorCode);
        Assert.Contains("token expired", exception.Message);
    }

    [Theory]
    [InlineData(408)]
    [InlineData(429)]
    [InlineData(503)]
    public void CreateException_BuildsARetryableException_ForTimeoutQuotaAndMaintenance(int code)
    {
        var exception = ZaloSdkErrorTaxonomy.CreateException(code, "slow down");

        Assert.IsType<ZaloBotRetryableException>(exception);
        Assert.Equal(code, exception.ErrorCode);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(403)]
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
    [InlineData(500)]
    public void CreateException_BuildsAPlainApiException_ForOtherCodes(int code)
    {
        var exception = ZaloSdkErrorTaxonomy.CreateException(code, "nope");

        Assert.Equal(typeof(ApiRequestException), exception.GetType());
        Assert.Equal(code, exception.ErrorCode);
    }

    [Fact]
    public void DefaultExceptionParser_DelegatesToTaxonomy_AndValidatesNull()
    {
        var parser = new DefaultExceptionParser();

        var tokenEx = parser.Parse(new ApiResponse { Ok = false, ErrorCode = 401, Description = "expired" });
        var retryEx = parser.Parse(new ApiResponse { Ok = false, ErrorCode = 429, Description = "quota" });
        var apiEx = parser.Parse(new ApiResponse { Ok = false, ErrorCode = 400, Description = "bad" });

        Assert.IsType<ZaloBotTokenException>(tokenEx);
        Assert.IsType<ZaloBotRetryableException>(retryEx);
        Assert.Equal(typeof(ApiRequestException), apiEx.GetType());
        Assert.Throws<ArgumentNullException>(() => parser.Parse(null!));
    }

    [Fact]
    public void RequestException_StoresOptionalHttpStatusCode()
    {
        var withoutStatus = new RequestException("plain");
        var withStatus = new RequestException("gateway", HttpStatusCode.BadGateway);
        var inner = new InvalidOperationException("inner");
        var withStatusAndInner = new RequestException("unavailable", HttpStatusCode.ServiceUnavailable, inner);

        Assert.Null(withoutStatus.HttpStatusCode);
        Assert.Equal(ZaloErrorCategory.Network, withoutStatus.Category);
        Assert.Equal(HttpStatusCode.BadGateway, withStatus.HttpStatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, withStatusAndInner.HttpStatusCode);
        Assert.Same(inner, withStatusAndInner.InnerException);
    }
}
