using Zalo.Bot.Tests.Integ.Framework;

namespace Zalo.Bot.Tests.Integ.Exceptions;

[Collection(Constants.TestCollections.Exceptions)]
[TestCaseOrderer(Constants.TestCaseOrderer, Constants.AssemblyName)]
public class ApiExceptionsTests(TestsFixture fixture) : TestClass(fixture)
{
    [OrderedFact("Should throw ZaloBotTokenException on unauthorized token")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.GetMe)]
    public async Task Should_Throw_Token_Exception_On_Unauthorized()
    {
        IZaloBotClient badClient = Fixture.CreateClient(new TestConfiguration
        {
            ApiToken = "0:unauthorized-token",
            RetryCount = 1,
            DefaultRetryTimeout = 1,
        });

        ZaloBotTokenException ex = await Assert.ThrowsAsync<ZaloBotTokenException>(
            () => badClient.GetMe()
        );

        Assert.Equal(ZaloErrorCode.Unauthorized, ex.ErrorCode);
    }

    [OrderedFact("Should throw ApiRequestException when sending message to invalid chat ID")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.SendMessage)]
    public async Task Should_Throw_ApiRequestException_On_Invalid_ChatId()
    {
        ApiRequestException ex = await Assert.ThrowsAnyAsync<ApiRequestException>(
            () => BotClient.SendMessage(
                chatId: "invalid-chat-id-000000",
                text: "Should fail"
            )
        );

        Assert.True(ex.ErrorCode > 0);
    }

    [OrderedFact("Should throw ApiRequestException when sending invalid photo URL")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.SendPhoto)]
    public async Task Should_Throw_ApiRequestException_On_Invalid_Photo_Url()
    {
        ApiRequestException ex = await Assert.ThrowsAnyAsync<ApiRequestException>(
            () => BotClient.SendPhoto(
                chatId: Fixture.TestChatId,
                photo: InputFile.FromUri("https://example.com/non-existent-image-404.png")
            )
        );

        Assert.True(ex.ErrorCode > 0);
    }
}
