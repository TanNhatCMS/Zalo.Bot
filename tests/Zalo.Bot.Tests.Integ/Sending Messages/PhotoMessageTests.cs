using Zalo.Bot.Tests.Integ.Framework;

namespace Zalo.Bot.Tests.Integ.Sending_Messages;

[Collection(Constants.TestCollections.SendPhotoMessage)]
[TestCaseOrderer(Constants.TestCaseOrderer, Constants.AssemblyName)]
public class PhotoMessageTests(TestsFixture fixture) : TestClass(fixture)
{
    [OrderedFact("Should upload photo via Stream with caption")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.SendPhoto)]
    public async Task Should_Send_Photo_Stream()
    {
        await using Stream stream = File.OpenRead(Constants.PathToFile.Photos.Logo);
        Message message = await BotClient.WithStreams(stream).SendPhoto(
            chatId: Fixture.TestChatId,
            photo: InputFile.FromStream(stream, "logo.png", "image/png"),
            caption: "Zalo.Bot integration photo stream"
        );

        Assert.False(string.IsNullOrWhiteSpace(message.MessageId));
    }

    [OrderedFact("Should upload photo via byte array")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.SendPhoto)]
    public async Task Should_Send_Photo_Bytes()
    {
        byte[] bytes = await File.ReadAllBytesAsync(Constants.PathToFile.Photos.Logo);
        Message message = await BotClient.SendPhoto(
            chatId: Fixture.TestChatId,
            photo: InputFile.FromBytes(bytes, "logo-bytes.png", "image/png"),
            caption: "Zalo.Bot integration photo bytes"
        );

        Assert.False(string.IsNullOrWhiteSpace(message.MessageId));
    }

    [OrderedFact("Should send photo via URL when SamplePhotoUrl is configured")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.SendPhoto)]
    public async Task Should_Send_Photo_Url()
    {
        if (string.IsNullOrWhiteSpace(Fixture.Configuration.SamplePhotoUrl))
        {
            return;
        }

        Message message = await BotClient.SendPhoto(
            chatId: Fixture.TestChatId,
            photo: InputFile.FromUri(Fixture.Configuration.SamplePhotoUrl),
            caption: "Zalo.Bot integration photo URL"
        );

        Assert.False(string.IsNullOrWhiteSpace(message.MessageId));
    }
}
