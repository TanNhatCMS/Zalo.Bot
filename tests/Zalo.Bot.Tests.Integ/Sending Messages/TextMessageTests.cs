using Zalo.Bot.Tests.Integ.Framework;

namespace Zalo.Bot.Tests.Integ.Sending_Messages;

[Collection(Constants.TestCollections.SendTextMessage)]
[TestCaseOrderer(Constants.TestCaseOrderer, Constants.AssemblyName)]
public class TextMessageTests(TestsFixture fixture) : TestClass(fixture)
{
    [OrderedFact("Should send plain text message")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.SendMessage)]
    public async Task Should_Send_Text_Message()
    {
        Message message = await BotClient.SendMessage(
            chatId: Fixture.TestChatId,
            text: "Hello from Zalo.Bot integration tests!"
        );

        Assert.False(string.IsNullOrWhiteSpace(message.MessageId));
        Assert.NotNull(message.Date);
    }

    [OrderedFact("Should send markdown formatted text message")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.SendMessage)]
    public async Task Should_Send_Markdown_Message()
    {
        Message message = await BotClient.SendMessage(
            chatId: Fixture.TestChatId,
            text: "*Bold* and _italic_ integration test",
            parseMode: "markdown"
        );

        Assert.False(string.IsNullOrWhiteSpace(message.MessageId));
    }

    [OrderedFact("Should send HTML formatted text message")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.SendMessage)]
    public async Task Should_Send_Html_Message()
    {
        Message message = await BotClient.SendMessage(
            chatId: Fixture.TestChatId,
            text: "<b>Bold</b> and <i>italic</i> integration test",
            parseMode: "html"
        );

        Assert.False(string.IsNullOrWhiteSpace(message.MessageId));
    }

    [OrderedFact("Should send text message with explicit TextStyles")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.SendMessage)]
    public async Task Should_Send_Message_With_TextStyles()
    {
        const string text = "Styled bold red text";
        Message message = await BotClient.SendMessage(
            chatId: Fixture.TestChatId,
            text: text,
            textStyles: [TextStyle.Of(7, 4, TextStyleCode.Bold, TextStyleCode.ColorRed)]
        );

        Assert.False(string.IsNullOrWhiteSpace(message.MessageId));
    }

    [OrderedFact("Should send text message to group chat when GroupChatId is configured")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.SendMessage)]
    public async Task Should_Send_Text_Message_To_Group()
    {
        if (Fixture.GroupChatId is null)
        {
            return;
        }

        Message message = await BotClient.SendMessage(
            chatId: Fixture.GroupChatId,
            text: "Hello group from Zalo.Bot integration tests!"
        );

        Assert.False(string.IsNullOrWhiteSpace(message.MessageId));
    }
}
