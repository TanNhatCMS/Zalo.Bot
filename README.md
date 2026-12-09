# .NET Client for Zalo Bot API

[![NuGet](https://img.shields.io/nuget/vpre/Zalo.Bot.svg?style=flat-square&label=Zalo.Bot&color=0068ff)](https://www.nuget.org/packages/Zalo.Bot)
[![Downloads](https://img.shields.io/nuget/dt/Zalo.Bot.svg?style=flat-square&label=Downloads)](https://www.nuget.org/packages/Zalo.Bot)
[![Zalo Bot API](https://img.shields.io/badge/Zalo_Bot_API-12_methods-0068ff.svg?style=flat-square)](https://bot.zapps.me/docs)
[![.NET 11](https://img.shields.io/badge/.NET-11.0-512bd4.svg?style=flat-square)](https://dotnet.microsoft.com/)
[![Build](https://img.shields.io/github/actions/workflow/status/TanNhatCMS/Zalo.Bot/nuget.yml?branch=main&style=flat-square&label=build)](https://github.com/TanNhatCMS/Zalo.Bot/actions/workflows/nuget.yml)
[![License](https://img.shields.io/github/license/TanNhatCMS/Zalo.Bot?style=flat-square&label=License)](LICENSE)
[![Coverage](https://img.shields.io/github/actions/workflow/status/TanNhatCMS/Zalo.Bot/coverage.yml?branch=main&style=flat-square&label=coverage)](https://github.com/TanNhatCMS/Zalo.Bot/actions/workflows/coverage.yml)

**Zalo.Bot** là thư viện .NET để gọi [Zalo Bot API] — giao diện HTTP cho lập trình viên xây dựng chatbot trên [Zalo].

> [!IMPORTANT]
> Gói trước đây có tên **`ZaloBot.Sdk`** (đã deprecated). Chuyển sang `Zalo.Bot`: đổi `PackageReference` và `using ZaloBot.Sdk…` → `using Zalo.Bot…` — API không đổi.

Xem 👉 [_Giới thiệu Zalo Bot_] 👈 để hiểu Zalo Bot là gì và làm được những gì.

Thư viện được chuyển thể từ [Telegram.Bot] (MIT): giữ lại phong cách API quen thuộc (`client.SendMessageAsync(...)`,
`StartReceiving`, `IUpdateHandler`), rút gọn về đúng **12 method** mà Zalo Bot API cung cấp, và bổ sung những phần
cần cho production: phân loại mã lỗi chính thức, retry/backoff, và **access token không bao giờ lọt ra exception hay log**.

| Package | Tài liệu SDK | Tài liệu Zalo Bot API | Báo lỗi |
|:-------:|:------------:|:---------------------:|:-------:|
| [nuget.org][NuGet package] | [src/Zalo.Bot/README.md] | [bot.zapps.me/docs][Zalo Bot API] | [Issues] |
| Feed chính thức (bản `.nupkg` cũng có trên [GitHub Releases]) | Wire contract, polling, lỗi & retry | Tài liệu chính thức (bản offline trong [`docs/`][offline docs]) | Báo lỗi, đề xuất tính năng |

## 🔨 Bắt đầu

### Cài đặt

```bash
dotnet add package Zalo.Bot
```

Mỗi phiên bản cũng có `.nupkg`/`.snupkg` đính kèm trên [GitHub Releases] — dùng khi cần feed cục bộ
(thêm `<add key="local" value="packages" />` vào `nuget.config`).

Gói cũng được đẩy lên **GitHub Packages** (`https://nuget.pkg.github.com/TanNhatCMS/index.json`). Feed này luôn cần
xác thực, kể cả với gói public: dùng personal access token (classic) có scope `read:packages`, và khai báo source
mapping để chỉ `Zalo.Bot` lấy từ GitHub còn mọi gói khác vẫn lấy từ nuget.org:

```xml
<configuration>
  <packageSources>
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
    <add key="github-tannhatcms" value="https://nuget.pkg.github.com/TanNhatCMS/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
    <packageSource key="github-tannhatcms"><package pattern="Zalo.Bot" /></packageSource>
  </packageSourceMapping>
</configuration>
```

```bash
dotnet nuget update source github-tannhatcms --username <github-user> --password <PAT> --store-password-in-clear-text
```

### Gửi tin nhắn đầu tiên

```csharp
using Zalo.Bot;

var bot = new ZaloBotClient("YOUR_ACCESS_TOKEN");

var me = await bot.GetMeAsync();
Console.WriteLine($"Xin chào, mình là {me.DisplayName}");

await bot.SendMessageAsync(chatId: "5128471675483426707", text: "Xin chào từ .NET!");
```

### Gửi tệp & media (URL hoặc `multipart/form-data`)

`SendPhotoAsync`, `SendVoiceAsync` và `SendFileAsync` đều hỗ trợ gửi tới cả chat 1-1 lẫn nhóm qua URL công khai hoặc tải trực tiếp bằng `InputFile` (`InputFile.FromFile`, `InputFile.FromStream`, `InputFile.FromBytes`):

```csharp
using Zalo.Bot;
using Zalo.Bot.Types;

// Gửi tệp qua URL (tối đa 20 MB)
await bot.SendFileAsync("5128471675483426707", "https://example.com/bao-cao.pdf", caption: "Báo cáo tháng");

// Tải tệp lên trực tiếp bằng multipart/form-data (tối đa 50 MB)
await bot.SendFileAsync("5128471675483426707", InputFile.FromFile("./bao-cao.pdf"), caption: "Báo cáo tháng");

// Tải ảnh (JPEG/PNG/WebP, <= 10 MB upload / <= 2 MB URL) và voice (.aac, <= 16 MB)
await bot.SendPhotoAsync("5128471675483426707", InputFile.FromBytes(pngBytes, "chart.png", "image/png"), caption: "Biểu đồ");
await bot.SendVoiceAsync("5128471675483426707", InputFile.FromStream(aacStream, "audio.aac", "audio/aac"));
```

### Echo bot (long polling)

```csharp
using Zalo.Bot;
using Zalo.Bot.Types;

using var cts = new CancellationTokenSource();
var bot = new ZaloBotClient("YOUR_ACCESS_TOKEN");

// Đăng ký OnUpdate tự khởi động vòng getUpdates; huỷ đăng ký cuối cùng sẽ dừng nó.
bot.OnUpdate += async update =>
{
    if (update is { ContentType: ContentType.Text, ChatId: { } chatId, Text: { } text })
        await bot.SendMessageAsync(chatId, $"Bạn vừa nói: {text}");
};
bot.OnError += (exception, source) =>
{
    Console.WriteLine($"[{source}] {exception.Message}");
    return Task.CompletedTask;
};

Console.WriteLine("Bot đang chạy, nhấn Enter để dừng...");
Console.ReadLine();
```

> Webhook và getUpdates **loại trừ nhau** trên Zalo: gọi `DeleteWebhookAsync()` trước khi polling.
> Production nên dùng webhook — parse body JSON của webhook bằng `ZaloBotClient.ParseWebhookUpdate(JsonElement)`.

### Lấy token bằng QR (không cần nhập token tay)

`ZaloBotLoginClient` port luồng login QR từ openclaw-zaloclawbot: xin session → lấy `LoginUrl`,
FE tự vẽ mã QR từ link đó (SDK **không** tạo mã QR, không thêm package nào) → chờ quét xong →
nhận `BotToken` rồi dùng như token thường. Chi tiết + code mẫu đầy đủ trong
[src/Zalo.Bot/README.md](src/Zalo.Bot/README.md) (mục "QR login").

```csharp
using Zalo.Bot;

var login = new ZaloBotLoginClient();
var result = await login.LoginAsync(session =>
{
    ShowQrCode(session.LoginUrl); // FE vẽ QR từ link; gọi lại mỗi khi có session mới
    return Task.CompletedTask;
});
if (!result.IsConnected) return; // hết hạn/timeout: xin session mới để có QR mới

var bot = new ZaloBotClient(result.BotToken!);
await bot.SendMessageAsync(chatId: "5128471675483426707", text: "Xin chào từ .NET!");
```

Lưu ý: `request-login` là GET không tham số, **không có callback** báo login xong — chỉ biết
quét xong bằng cách poll `get-login-status` mỗi 1,5 giây; session/QR hết hạn sau 5 phút thì xin
session mới. SDK không lưu credential — tự lưu token an toàn phía caller.

## ✨ Tính năng

- **Đủ 12 method** của Zalo Bot API: `getMe`, `getUpdates`, `sendMessage` (kèm `parse_mode` và `text_styles`),
  `sendPhoto`, `sendSticker`, `sendVoice`, `sendFile`, `sendChatAction`, `setWebhook`, `testWebhook`, `deleteWebhook`, `getWebhookInfo` — hỗ trợ gửi URL hoặc upload `multipart/form-data` (`InputFile`) cho `sendPhoto`, `sendVoice`, `sendFile`, và `TestWebhookAsync()` trả về `WebhookVerification` (7 `outcome`, gồm `webhook.err.unreachable`; giới hạn ngày `error_code: 426`).
- **Polling dựng sẵn** theo mô hình Telegram.Bot: `StartReceiving`, `ReceiveAsync`, `IUpdateHandler`,
  `DropPendingUpdatesAsync`, hoặc sự kiện `OnUpdate`/`OnError`; tương thích webhook schema `7/12/2026` (`message.file.received`, `message.link.received`, `CHAT_FILE`, `CHAT_LINK`, `sticker_url`, `FileUrl`/`FileName`/`FileSize`/`LinkUrl`/`Title`/`Description`/`ThumbnailUrl`).
- **Login QR lấy token** (`ZaloBotLoginClient`, port từ openclaw-zaloclawbot): xin session → FE vẽ QR
  từ `LoginUrl` (SDK không tạo QR) → poll `get-login-status` mỗi 1,5 giây cho tới khi quét xong →
  nhận `BotToken`; session hết hạn sau 5 phút thì xin session mới. Không có callback báo login xong.
- **Phân loại lỗi chính thức (17 mã `400..503`)**: 401 → `ZaloBotTokenException`, 408/429 (hạn mức tháng)/503 (bảo trì) → retry có backoff (`ZaloBotRetryableException`),
  403 (Internal server error) → retry đúng một lần, lỗi mạng → `ZaloBotNetworkException`, các mã non-retryable (`400`, `404`, `410`, `422`–`426`, `428`, `431`–`433`) → fail fast (`ApiRequestException`).
- **Vệ sinh token**: token chỉ nằm trong URL request; mọi message exception và trích đoạn body đều đi qua `TokenSanitizer`.
- **Parse phòng thủ**: payload lạ không bao giờ ném lỗi — update không nhận ra thành `ContentType.Unknown`.
- **Không phụ thuộc NuGet nào**: chỉ dùng `System.Text.Json` có sẵn trong shared framework.

## 🚧 Nền tảng hỗ trợ

Thư viện target **.NET 11** (`net11.0`).

## ✅ Độ chính xác & kiểm thử

Mọi method được kiểm thử bằng unit test (NUnit + Shouldly) với `FakeHttpMessageHandler` — kiểm tra URL, verb,
JSON body, ánh xạ kết quả và từng nhánh của bảng mã lỗi. Tên method API được ghim theo tài liệu chính thức
(`ApiConventionsTests`), nên test cũng là ví dụ dùng từng method.

Workflow [Test Coverage] chạy trên mỗi push/PR và đăng báo cáo vào Job Summary.

```bash
dotnet build Zalo.Bot.slnx -c Release
dotnet test Zalo.Bot.slnx -c Release --no-build
```

## 📦 Phát hành

Workflow [`nuget.yml`][Build & Pack] build, test và pack trên mỗi push/PR (`X.Y.Z-ci.<run>`, artifact `nuget`).
Push tag `vX.Y.Z` sẽ pack phiên bản `X.Y.Z`, tạo GitHub Release kèm `.nupkg`/`.snupkg`, rồi publish lên nuget.org
bằng [Trusted Publishing] — GitHub cấp OIDC token, nuget.org đổi lấy API key tạm 1 giờ, **không lưu API key nào trong repo**.

```bash
git tag v1.0.4 && git push origin v1.0.4
```

Xem chi tiết thay đổi qua từng phiên bản tại [CHANGELOG.md].

## 🗂 Tham khảo

- [Tài liệu SDK chi tiết][src/Zalo.Bot/README.md] — wire contract, rich text, polling, lỗi & retry, cách thêm method mới
- [Lịch sử thay đổi][CHANGELOG.md] — ghi chú phát hành và các thay đổi theo từng phiên bản
- [Hướng dẫn cho contributor & AI agents][AGENTS.md] ([CLAUDE.md]) — cấu trúc repo, quy ước code và kiểm thử
- [Zalo Bot API] — tài liệu chính thức ([bản offline][offline docs])
- [Telegram.Bot] — thư viện gốc mà SDK được chuyển thể từ đó

<br/>

> [!NOTE]
> Phát hành theo giấy phép [MIT](LICENSE). Một phần mã nguồn chuyển thể từ [Telegram.Bot] theo giấy phép MIT — xem [`LICENSE-Telegram.Bot.txt`](src/Zalo.Bot/LICENSE-Telegram.Bot.txt).

<!-- ---- -->

[Zalo Bot API]: https://bot.zapps.me/docs
[Zalo]: https://zalo.me/
[_Giới thiệu Zalo Bot_]: https://bot.zapps.me/docs
[Telegram.Bot]: https://github.com/TelegramBots/Telegram.Bot
[GitHub Releases]: https://github.com/TanNhatCMS/Zalo.Bot/releases
[NuGet package]: https://www.nuget.org/packages/Zalo.Bot
[Trusted Publishing]: https://learn.microsoft.com/nuget/nuget-org/trusted-publishing
[Issues]: https://github.com/TanNhatCMS/Zalo.Bot/issues
[src/Zalo.Bot/README.md]: src/Zalo.Bot/README.md
[CHANGELOG.md]: CHANGELOG.md
[AGENTS.md]: AGENTS.md
[CLAUDE.md]: CLAUDE.md
[offline docs]: docs
[Test Coverage]: https://github.com/TanNhatCMS/Zalo.Bot/actions/workflows/coverage.yml
[Build & Pack]: .github/workflows/nuget.yml
