using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace Zalo.Bot.Tests.Integ.Framework;

public sealed class ConfigurationProvider
{
    public TestConfiguration Configuration { get; }

    public ConfigurationProvider()
    {
        Configuration = Load();
    }

    public static bool IsConfigured() => Load().HasApiToken;

    public static TestConfiguration Load()
    {
        TestConfiguration config = new();

        ApplyJsonFile(config, ResolveConfigPath("appsettings.json"));
        ApplyJsonFile(config, ResolveConfigPath("appsettings.Development.json"));
        ApplyEnvironmentVariables(config);

        Validator.ValidateObject(config, new ValidationContext(config), validateAllProperties: true);
        return config;
    }

    private static string ResolveConfigPath(string fileName)
    {
        string baseDirPath = Path.Combine(AppContext.BaseDirectory, fileName);
        if (File.Exists(baseDirPath))
        {
            return baseDirPath;
        }

        return Path.Combine(Directory.GetCurrentDirectory(), fileName);
    }

    private static void ApplyJsonFile(TestConfiguration config, string path)
    {
        if (!File.Exists(path))
        {
            return;
        }

        using FileStream stream = File.OpenRead(path);
        using JsonDocument doc = JsonDocument.Parse(stream);
        if (doc.RootElement.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        JsonElement root = doc.RootElement;
        if (TryGetString(root, nameof(TestConfiguration.ApiToken), out string? apiToken)) config.ApiToken = apiToken ?? string.Empty;
        if (TryGetString(root, nameof(TestConfiguration.TestChatId), out string? testChatId)) config.TestChatId = testChatId;
        if (TryGetString(root, nameof(TestConfiguration.GroupChatId), out string? groupChatId)) config.GroupChatId = groupChatId;
        if (TryGetString(root, nameof(TestConfiguration.WebhookUrl), out string? webhookUrl)) config.WebhookUrl = webhookUrl;
        if (TryGetString(root, nameof(TestConfiguration.WebhookSecretToken), out string? secret)) config.WebhookSecretToken = secret;
        if (TryGetString(root, nameof(TestConfiguration.StickerId), out string? stickerId)) config.StickerId = stickerId;
        if (TryGetString(root, nameof(TestConfiguration.SamplePhotoUrl), out string? photoUrl)) config.SamplePhotoUrl = photoUrl;
        if (TryGetString(root, nameof(TestConfiguration.SampleVoiceUrl), out string? voiceUrl)) config.SampleVoiceUrl = voiceUrl;
        if (TryGetString(root, nameof(TestConfiguration.SampleFileUrl), out string? fileUrl)) config.SampleFileUrl = fileUrl;

        if (root.TryGetProperty(nameof(TestConfiguration.AllowedUserIds), out JsonElement allowedEl)
            && allowedEl.ValueKind == JsonValueKind.Array)
        {
            config.AllowedUserIds = allowedEl.EnumerateArray()
                .Where(e => e.ValueKind == JsonValueKind.String)
                .Select(e => e.GetString()!)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToArray();
        }

        if (root.TryGetProperty(nameof(TestConfiguration.RetryCount), out JsonElement retryEl)
            && retryEl.TryGetInt32(out int retryCount))
        {
            config.RetryCount = retryCount;
        }

        if (root.TryGetProperty(nameof(TestConfiguration.DefaultRetryTimeout), out JsonElement timeoutEl)
            && timeoutEl.TryGetInt32(out int timeout))
        {
            config.DefaultRetryTimeout = timeout;
        }
    }

    private static void ApplyEnvironmentVariables(TestConfiguration config)
    {
        if (GetEnv("ZaloBot_ApiToken") is { } apiToken) config.ApiToken = apiToken;
        if (GetEnv("ZaloBot_TestChatId") is { } testChatId) config.TestChatId = testChatId;
        if (GetEnv("ZaloBot_GroupChatId") is { } groupChatId) config.GroupChatId = groupChatId;
        if (GetEnv("ZaloBot_WebhookUrl") is { } webhookUrl) config.WebhookUrl = webhookUrl;
        if (GetEnv("ZaloBot_WebhookSecretToken") is { } secret) config.WebhookSecretToken = secret;
        if (GetEnv("ZaloBot_StickerId") is { } stickerId) config.StickerId = stickerId;
        if (GetEnv("ZaloBot_SamplePhotoUrl") is { } photoUrl) config.SamplePhotoUrl = photoUrl;
        if (GetEnv("ZaloBot_SampleVoiceUrl") is { } voiceUrl) config.SampleVoiceUrl = voiceUrl;
        if (GetEnv("ZaloBot_SampleFileUrl") is { } fileUrl) config.SampleFileUrl = fileUrl;

        if (GetEnv("ZaloBot_AllowedUserIds") is { } allowed)
        {
            config.AllowedUserIds = allowed.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        if (GetEnv("ZaloBot_RetryCount") is { } retryStr
            && int.TryParse(retryStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int retryCount))
        {
            config.RetryCount = retryCount;
        }

        if (GetEnv("ZaloBot_DefaultRetryTimeout") is { } timeoutStr
            && int.TryParse(timeoutStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int timeout))
        {
            config.DefaultRetryTimeout = timeout;
        }
    }

    private static bool TryGetString(JsonElement obj, string propertyName, out string? value)
    {
        if (obj.TryGetProperty(propertyName, out JsonElement prop) && prop.ValueKind == JsonValueKind.String)
        {
            value = prop.GetString();
            return true;
        }

        value = null;
        return false;
    }

    private static string? GetEnv(string name)
    {
        string? value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
