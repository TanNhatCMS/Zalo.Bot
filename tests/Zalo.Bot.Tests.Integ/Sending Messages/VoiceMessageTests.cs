using Zalo.Bot.Tests.Integ.Framework;

namespace Zalo.Bot.Tests.Integ.Sending_Messages;

[Collection(Constants.TestCollections.SendVoiceMessage)]
[TestCaseOrderer(Constants.TestCaseOrderer, Constants.AssemblyName)]
public class VoiceMessageTests(TestsFixture fixture) : TestClass(fixture)
{
    [OrderedFact("Should upload voice (.aac) via Stream")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.SendVoice)]
    public async Task Should_Send_Voice_Stream()
    {
        await using Stream stream = File.OpenRead(Constants.PathToFile.Audio.SampleAac);
        Message message = await BotClient.WithStreams(stream).SendVoice(
            chatId: Fixture.TestChatId,
            voice: InputFile.FromStream(stream, "sample.aac", "audio/aac")
        );

        Assert.False(string.IsNullOrWhiteSpace(message.MessageId));
    }

    [OrderedFact("Should send voice via URL when SampleVoiceUrl is configured")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.SendVoice)]
    public async Task Should_Send_Voice_Url()
    {
        if (string.IsNullOrWhiteSpace(Fixture.Configuration.SampleVoiceUrl))
        {
            return;
        }

        Message message = await BotClient.SendVoice(
            chatId: Fixture.TestChatId,
            voice: InputFile.FromUri(Fixture.Configuration.SampleVoiceUrl)
        );

        Assert.False(string.IsNullOrWhiteSpace(message.MessageId));
    }
}
