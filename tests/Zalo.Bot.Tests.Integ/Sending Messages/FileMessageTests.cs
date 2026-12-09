using Zalo.Bot.Tests.Integ.Framework;

namespace Zalo.Bot.Tests.Integ.Sending_Messages;

[Collection(Constants.TestCollections.SendFileMessage)]
[TestCaseOrderer(Constants.TestCaseOrderer, Constants.AssemblyName)]
public class FileMessageTests(TestsFixture fixture) : TestClass(fixture)
{
    [OrderedFact("Should upload PDF file via Stream with custom fileName and caption")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.SendFile)]
    public async Task Should_Send_Pdf_File_Stream()
    {
        await using Stream stream = File.OpenRead(Constants.PathToFile.Documents.SamplePdf);
        Message message = await BotClient.WithStreams(stream).SendFile(
            chatId: Fixture.TestChatId,
            file: InputFile.FromStream(stream, "sample.pdf", "application/pdf"),
            fileName: "integ-sample.pdf",
            caption: "Zalo.Bot integration PDF upload"
        );

        Assert.False(string.IsNullOrWhiteSpace(message.MessageId));
    }

    [OrderedFact("Should upload text file via byte array")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.SendFile)]
    public async Task Should_Send_Text_File_Bytes()
    {
        byte[] bytes = await File.ReadAllBytesAsync(Constants.PathToFile.Documents.NotesTxt);
        Message message = await BotClient.SendFile(
            chatId: Fixture.TestChatId,
            file: InputFile.FromBytes(bytes, "notes.txt", "text/plain"),
            caption: "Zalo.Bot integration text file"
        );

        Assert.False(string.IsNullOrWhiteSpace(message.MessageId));
    }

    [OrderedFact("Should send file via URL when SampleFileUrl is configured")]
    [Trait(Constants.MethodTraitName, Constants.ZaloBotApiMethods.SendFile)]
    public async Task Should_Send_File_Url()
    {
        if (string.IsNullOrWhiteSpace(Fixture.Configuration.SampleFileUrl))
        {
            return;
        }

        Message message = await BotClient.SendFile(
            chatId: Fixture.TestChatId,
            file: InputFile.FromUri(Fixture.Configuration.SampleFileUrl),
            caption: "Zalo.Bot integration file URL"
        );

        Assert.False(string.IsNullOrWhiteSpace(message.MessageId));
    }
}
