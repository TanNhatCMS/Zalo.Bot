using Zalo.Bot.Tests.Integ.Framework;

namespace Zalo.Bot.Tests.Integ.Getting_Updates;

[Collection(Constants.TestCollections.GettingUpdates)]
[TestCaseOrderer(Constants.TestCaseOrderer, Constants.AssemblyName)]
public class GettingUpdatesTests(TestsFixture fixture) : TestClass(fixture)
{
    [OrderedFact("Should pass API Token test with valid token")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.GetMe)]
    public async Task Should_Pass_Test_Api_Token()
    {
        bool result = await BotClient.TestApi();

        Assert.True(result);
    }

    [OrderedFact("Should fail API Token test with invalid token")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.GetMe)]
    public async Task Should_Fail_Test_Api_Token()
    {
        IZaloBotClient badClient = Fixture.CreateClient(new TestConfiguration
        {
            ApiToken = "0:invalid-token-for-integration-tests",
            RetryCount = 1,
            DefaultRetryTimeout = 1,
        });

        bool result = await badClient.TestApi();

        Assert.False(result);
    }

    [OrderedFact("Should get bot user info")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.GetMe)]
    public async Task Should_Get_Bot_User()
    {
        User botUser = await BotClient.GetMe();

        Assert.NotNull(botUser);
        Assert.False(string.IsNullOrWhiteSpace(botUser.Id));
    }

    [OrderedFact("Should be aborted by global cancellation token")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.GetUpdates)]
    public async Task Should_Abort_Request_By_GlobalCancelToken()
    {
        using CancellationTokenSource globalCts = new();
        IZaloBotClient botClient = Fixture.CreateClient(Fixture.Configuration, globalCts.Token);
        await globalCts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => botClient.GetUpdates());
    }

    [OrderedFact("Should poll getUpdates and drop pending updates")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.GetUpdates)]
    public async Task Should_Get_Updates_And_Drop_Pending()
    {
        Update[] updates = await BotClient.GetUpdates(timeoutSeconds: 0, limit: 10);
        Assert.NotNull(updates);

        _ = await BotClient.DropPendingUpdates();
    }

    [OrderedFact("Should receive a text message update from tester")]
    [Trait(Constants.CategoryTraitName, Constants.InteractiveCategoryValue)]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.GetUpdates)]
    public async Task Should_Receive_Text_Message_From_Tester()
    {
        await Fixture.UpdateReceiver.DiscardNewUpdatesAsync();
        await Fixture.SendTestInstructionsAsync("Please send any text message to the bot in this chat.");

        Update update = await Fixture.UpdateReceiver.GetUpdateAsync(
            predicate: u => u.ChatId == Fixture.TestChatId.ToString() && !string.IsNullOrWhiteSpace(u.Text),
            contentTypes: ContentType.Text
        );

        Assert.Equal(ContentType.Text, update.ContentType);
        Assert.False(string.IsNullOrWhiteSpace(update.Text));
        Assert.NotNull(update.Message);
    }
}
