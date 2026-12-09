using Zalo.Bot.Tests.Integ.Framework.XunitExtensions;

namespace Zalo.Bot.Tests.Integ.Framework;

public static class Constants
{
    public const string CategoryTraitName = "Category";

    public const string InteractiveCategoryValue = "Interactive";

    public const string MethodTraitName = "Method";

    public const string AssemblyName = "Zalo.Bot.Tests.Integ";

    public const string MissingApiTokenSkipReason =
        "Integration tests require ApiToken (set ZaloBot_ApiToken environment variable or appsettings.Development.json).";

    public const string TestCaseOrderer =
        $"{AssemblyName}.{nameof(Framework)}.{nameof(Framework.TestCaseOrderer)}";

    public const string TestCaseDiscoverer =
        $"{AssemblyName}.{nameof(Framework)}.{nameof(XunitExtensions)}.{nameof(RetryFactDiscoverer)}";

    public const string TestCollectionOrderer =
        $"{AssemblyName}.{nameof(Framework)}.{nameof(Framework.TestCollectionOrderer)}";

    public const string TestFramework =
        $"{AssemblyName}.{nameof(Framework)}.{nameof(XunitExtensions)}.{nameof(XunitTestFrameworkWithAssemblyFixture)}";

    public static class TestCollections
    {
        public const string GettingUpdates = "Getting Updates";
        public const string Webhook = "Webhook";
        public const string SendTextMessage = "Sending Text Messages";
        public const string SendPhotoMessage = "Sending Photo Messages";
        public const string SendVoiceMessage = "Sending Voice Messages";
        public const string SendFileMessage = "Sending File Messages";
        public const string SendStickerAndAction = "Sending Sticker & Chat Action";
        public const string Exceptions = "Bot API Exceptions";
    }

    public static class PathToFile
    {
        private const string FilesDir = "Files/";

        public static class Documents
        {
            private const string DocumentDir = $"{FilesDir}Document/";
            public const string SamplePdf = $"{DocumentDir}sample.pdf";
            public const string NotesTxt = $"{DocumentDir}notes.txt";
        }

        public static class Photos
        {
            private const string PhotoDir = $"{FilesDir}Photo/";
            public const string Logo = $"{PhotoDir}logo.png";
        }

        public static class Audio
        {
            private const string AudioDir = $"{FilesDir}Audio/";
            public const string SampleAac = $"{AudioDir}sample.aac";
        }
    }

    public static class ZaloBotApiMethods
    {
        public const string GetMe = "getMe";
        public const string GetUpdates = "getUpdates";
        public const string SendMessage = "sendMessage";
        public const string SendPhoto = "sendPhoto";
        public const string SendSticker = "sendSticker";
        public const string SendVoice = "sendVoice";
        public const string SendFile = "sendFile";
        public const string SendChatAction = "sendChatAction";
        public const string SetWebhook = "setWebhook";
        public const string TestWebhook = "testWebhook";
        public const string DeleteWebhook = "deleteWebhook";
        public const string GetWebhookInfo = "getWebhookInfo";
    }
}
