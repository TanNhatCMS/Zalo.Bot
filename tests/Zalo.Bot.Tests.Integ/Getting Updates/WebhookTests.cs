using Zalo.Bot.Tests.Integ.Framework;

namespace Zalo.Bot.Tests.Integ.Getting_Updates;

/// <summary>Webhook integration tests. Ensures webhook is removed after each test so polling stays active.</summary>
[Collection(Constants.TestCollections.Webhook)]
[TestCaseOrderer(Constants.TestCaseOrderer, Constants.AssemblyName)]
public class WebhookTests(TestsFixture fixture) : TestClass(fixture), IDisposable
{
    public void Dispose()
    {
        if (Fixture.IsInitialized)
        {
            BotClient.DeleteWebhook().GetAwaiter().GetResult();
        }

        GC.SuppressFinalize(this);
    }

    [OrderedFact("Should get current webhook info")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.GetWebhookInfo)]
    public async Task Should_Get_Webhook_Info()
    {
        WebhookInfo? info = await BotClient.GetWebhookInfo();

        Assert.NotNull(info);
    }

    [OrderedFact("Should set and test webhook when WebhookUrl and WebhookSecretToken are configured")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.SetWebhook)]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.TestWebhook)]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.GetWebhookInfo)]
    public async Task Should_Set_And_Test_Webhook()
    {
        if (string.IsNullOrWhiteSpace(Fixture.Configuration.WebhookUrl)
            || string.IsNullOrWhiteSpace(Fixture.Configuration.WebhookSecretToken))
        {
            return;
        }

        SetWebhookResult result = await BotClient.SetWebhook(
            url: Fixture.Configuration.WebhookUrl,
            secretToken: Fixture.Configuration.WebhookSecretToken
        );

        Assert.Equal(Fixture.Configuration.WebhookUrl, result.Url);

        WebhookInfo? info = await BotClient.GetWebhookInfo();
        Assert.NotNull(info);
        Assert.Equal(Fixture.Configuration.WebhookUrl, info.Url);

        WebhookVerification verification = await BotClient.TestWebhook();
        Assert.NotNull(verification);
    }

    [OrderedFact("Should delete webhook")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.DeleteWebhook)]
    public async Task Should_Delete_Webhook()
    {
        bool deleted = await BotClient.DeleteWebhook();

        Assert.True(deleted);
    }
}
