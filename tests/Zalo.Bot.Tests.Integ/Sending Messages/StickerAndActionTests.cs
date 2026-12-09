using Zalo.Bot.Tests.Integ.Framework;

namespace Zalo.Bot.Tests.Integ.Sending_Messages;

[Collection(Constants.TestCollections.SendStickerAndAction)]
[TestCaseOrderer(Constants.TestCaseOrderer, Constants.AssemblyName)]
public class StickerAndActionTests(TestsFixture fixture) : TestClass(fixture)
{
    [OrderedFact("Should send typing chat action")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.SendChatAction)]
    public async Task Should_Send_Chat_Action_Typing()
    {
        bool sent = await BotClient.SendChatAction(
            chatId: Fixture.TestChatId,
            action: ChatAction.Typing
        );

        Assert.True(sent);
    }

    [OrderedFact("Should send sticker when StickerId is configured")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.SendSticker)]
    public async Task Should_Send_Sticker()
    {
        if (string.IsNullOrWhiteSpace(Fixture.Configuration.StickerId))
        {
            return;
        }

        Message message = await BotClient.SendSticker(
            chatId: Fixture.TestChatId,
            sticker: Fixture.Configuration.StickerId
        );

        Assert.False(string.IsNullOrWhiteSpace(message.MessageId));
    }
}
