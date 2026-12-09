# Hướng dẫn nâng cấp lên Zalo.Bot v2.0.0

Tài liệu này hướng dẫn nâng cấp mã nguồn từ **Zalo.Bot `v1.x`** (`1.0.x` / `1.1.0`) lên **`v2.0.0`** — phiên bản đồng bộ thiết kế API, namespace, `InputFile` và bộ kiểm thử xUnit theo phong cách [Telegram.Bot](https://github.com/TelegramBots/Telegram.Bot).

> [!NOTE]
> Nếu dự án của bạn đang ở `v1.0.x`, ngoài các thay đổi `v1.1.0 → v2.0.0` bên dưới, lưu ý `TestWebhook()` trả về `WebhookVerification` (thay cho `bool` từ `v1.0.x`), và `SendFile` đã được bổ sung (tổng 12 method). Xem thêm [CHANGELOG.md](CHANGELOG.md).

---

## Phần 1: Hướng dẫn nâng cấp dành cho lập trình viên (`v1.x` → `v2.0.0`)

### Tóm tắt Breaking Changes

| Hạng mục | Trước (`v1.x`) | Sau (`v2.0.0`) |
| --- | --- | --- |
| Namespace lỗi | `Zalo.Bot.Errors` | `Zalo.Bot.Exceptions` (bổ sung `IExceptionParser`, `DefaultExceptionParser`, `RequestException.HttpStatusCode`) |
| Namespace enum | `Zalo.Bot.Types` (`ContentType`, `static class ChatAction`) | `Zalo.Bot.Types.Enums` (`ContentType`, `enum ChatAction`, `enum FileType`) |
| Thuộc tính `Update` | `update.UpdateId` | `update.Id` (vẫn ánh xạ từ JSON `update_id`) |
| Tên 12 API method + `DropPendingUpdates` | `GetMeAsync`, `SendMessageAsync`, `DropPendingUpdatesAsync`, ... | Bỏ hậu tố `Async`: `GetMe`, `GetUpdates`, `SendMessage`, `SendPhoto`, `SendSticker`, `SendVoice`, `SendFile`, `SendChatAction`, `SetWebhook`, `TestWebhook`, `DeleteWebhook`, `GetWebhookInfo`, `DropPendingUpdates` |
| Polling & QR Login (`*Async` giữ nguyên) | `ReceiveAsync`, `StartReceiving`, `IUpdateHandler.HandleUpdateAsync`/`HandleErrorAsync`, `ZaloBotLoginClient.*Async` | **Giữ nguyên** (thêm `ReceiveAsync<TUpdateHandler>()`) |
| Gửi media (`SendPhoto`, `SendVoice`, `SendFile`) | Overload tách riêng `(string)` và `(InputFile)`; `fileUrl:` / `voiceUrl:` | Thống nhất nhận `InputFile` (`InputFileUrl`, `InputFileStream`, `InputFileId`), hỗ trợ chuyển đổi ngầm từ `string`/`Uri`/`Stream` |
| Request gửi media | `SendPhotoRequest.Photo` (`string?`) + `PhotoFile`; `SendVoiceRequest.VoiceUrl` + `Voice`; `SendFileRequest.FileUrl` + `File` | Thống nhất `required InputFile`: `SendPhotoRequest.Photo`, `SendVoiceRequest.Voice`, `SendFileRequest.File` |
| Constructor `ZaloBotClient` | `(options, httpClient?, timeProvider?)` / `(token, options?, httpClient?, timeProvider?)` | Chèn `CancellationToken cancellationToken = default` **trước** `TimeProvider? timeProvider = default` |
| Thành viên mới trên `IZaloBotClient` | — | `LocalBotServer`, `BotId`, `GlobalCancelToken`, `ExceptionsParser`, `TestApi(CancellationToken)` |
| Kiểm tra token/zbsk rỗng | `ArgumentException` | `ArgumentException.ThrowIfNullOrWhiteSpace` (`token` null ném `ArgumentNullException` — lớp con của `ArgumentException`) |

---

### Chi tiết từng thay đổi & ví dụ Trước / Sau

#### 1. Namespace `Zalo.Bot.Errors` → `Zalo.Bot.Exceptions`

Toàn bộ exception và phân loại mã lỗi (`ApiRequestException`, `RequestException`, `InvalidJsonException`, `ZaloBotNetworkException`, `ZaloBotRetryableException`, `ZaloBotTokenException`, `ZaloErrorCategory`, `ZaloErrorCode`, `ZaloSdkErrorTaxonomy`) chuyển sang namespace `Zalo.Bot.Exceptions`, đồng thời bổ sung `IExceptionParser`, `DefaultExceptionParser`, và `RequestException.HttpStatusCode` (`HttpStatusCode?`).

**Trước (v1.x):**

```csharp
using Zalo.Bot.Errors;

try
{
    await bot.SendMessageAsync(chatId, "Xin chào");
}
catch (ZaloBotTokenException ex) when (ex.ErrorCode == ZaloErrorCode.Unauthorized)
{
    Console.WriteLine($"Token lỗi ({ex.Category}): {ex.Message}");
}
```

**Sau (v2.0.0):**

```csharp
using Zalo.Bot.Exceptions;

try
{
    await bot.SendMessage(chatId, "Xin chào");
}
catch (ZaloBotTokenException ex) when (ex.ErrorCode == ZaloErrorCode.Unauthorized)
{
    Console.WriteLine($"Token lỗi ({ex.Category}, HTTP {ex.HttpStatusCode}): {ex.Message}");
}
```

#### 2. Namespace `Zalo.Bot.Types.Enums` & `enum ChatAction`

`ContentType`, `ChatAction` và `FileType` nằm trong `Zalo.Bot.Types.Enums`. Đặc biệt, `ChatAction` chuyển từ `static class` chứa hằng `string` (`"typing"`, `"upload_photo"`) sang `enum ChatAction { Typing = 1, UploadPhoto }` (serialize qua `EnumConverter<ChatAction>` thành `"typing"` / `"upload_photo"`).

**Trước (v1.x):**

```csharp
using Zalo.Bot.Types;

await bot.SendChatActionAsync(chatId, ChatAction.Typing);
await bot.SendChatActionAsync(chatId, "upload_photo");

if (update.ContentType == ContentType.Text) { /* ... */ }
```

**Sau (v2.0.0):**

```csharp
using Zalo.Bot.Types.Enums;

await bot.SendChatAction(chatId, ChatAction.Typing);
await bot.SendChatAction(chatId, ChatAction.UploadPhoto);

if (update.ContentType == ContentType.Text) { /* ... */ }
```

#### 3. `Update.UpdateId` → `Update.Id`

Thuộc tính định danh trên `Update` đổi tên thành `Id` (vẫn gắn `[JsonPropertyName("update_id")]`).

**Trước (v1.x):**

```csharp
long nextOffset = updates[^1].UpdateId + 1;
```

**Sau (v2.0.0):**

```csharp
long nextOffset = updates[^1].Id + 1;
```

#### 4. Bỏ hậu tố `Async` trên 12 API extension methods & `DropPendingUpdates`

Các extension method gọi Bot API trên `IZaloBotClient` bỏ hậu tố `Async` để khớp `Telegram.Bot` v22+:

- `GetMe`, `GetUpdates`, `SendMessage`, `SendPhoto`, `SendSticker`, `SendVoice`, `SendFile`, `SendChatAction`, `SetWebhook`, `TestWebhook`, `DeleteWebhook`, `GetWebhookInfo`
- `DropPendingUpdates`

Các phương thức **vẫn giữ hậu tố `Async`**:

- `IZaloBotClient` polling extensions: `ReceiveAsync` (bổ sung thêm `ReceiveAsync<TUpdateHandler>()`) — cùng với `StartReceiving` / `StartReceiving<TUpdateHandler>()`
- `IUpdateHandler`: `HandleUpdateAsync`, `HandleErrorAsync`
- `ZaloBotLoginClient`: `RequestLoginAsync`, `WaitForLoginAsync`, `LoginAsync`

**Trước (v1.x):**

```csharp
var me = await bot.GetMeAsync(ct);
await bot.DeleteWebhookAsync(ct);
var nextOffset = await bot.DropPendingUpdatesAsync(ct);
var info = await bot.GetWebhookInfoAsync(ct);
var setResult = await bot.SetWebhookAsync("https://app.example.com/hook", "my-secret-token", ct);
var check = await bot.TestWebhookAsync(ct);

var updates = await bot.GetUpdatesAsync(offset: nextOffset, timeoutSeconds: 25, cancellationToken: ct);
await bot.SendMessageAsync(chatId, "Hello", cancellationToken: ct);
await bot.SendStickerAsync(chatId, stickerId, ct);

// Polling & QR Login giữ *Async:
await bot.ReceiveAsync(handler, receiverOptions, ct);
var loginResult = await loginClient.LoginAsync(onSessionReady, cancellationToken: ct);
```

**Sau (v2.0.0):**

```csharp
var me = await bot.GetMe(ct);
await bot.DeleteWebhook(ct);
var nextOffset = await bot.DropPendingUpdates(ct);
var info = await bot.GetWebhookInfo(ct);
var setResult = await bot.SetWebhook("https://app.example.com/hook", "my-secret-token", ct);
var check = await bot.TestWebhook(ct);

var updates = await bot.GetUpdates(offset: nextOffset, timeoutSeconds: 25, cancellationToken: ct);
await bot.SendMessage(chatId, "Hello", cancellationToken: ct);
await bot.SendSticker(chatId, stickerId, ct);

// Polling & QR Login giữ nguyên *Async (thêm ReceiveAsync<TUpdateHandler>()):
await bot.ReceiveAsync<MyUpdateHandler>(receiverOptions, ct);
var loginResult = await loginClient.LoginAsync(onSessionReady, cancellationToken: ct);
```

#### 5. Hệ thống `InputFile` (`InputFileUrl`, `InputFileStream`, `InputFileId`) & các request gửi media

`InputFile` nay là `abstract class` với 3 lớp con: `InputFileUrl`, `InputFileStream`, `InputFileId`. Có đủ các factory `InputFile.FromUri`, `InputFile.FromStream`, `InputFile.FromBytes`, `InputFile.FromFile`, `InputFile.FromFileId`, `InputFile.FromString` và chuyển đổi ngầm từ `string`, `Uri`, `Stream`.

- Khi gọi `SendPhoto`, `SendVoice`, `SendFile` với URL dạng `string` theo vị trí tham số (positional), chuyển đổi ngầm `string` → `InputFile` hoạt động tự động.
- Nếu trước đây bạn truyền **tên tham số** `voiceUrl:` hoặc `fileUrl:`, cần đổi sang `voice:` hoặc `file:` (hoặc `InputFile.FromUri(...)`).
- Nếu bạn khởi tạo trực tiếp `SendPhotoRequest`, `SendVoiceRequest`, `SendFileRequest`: bỏ `PhotoFile`, `VoiceUrl`, `FileUrl` — chỉ gán thuộc tính bắt buộc `Photo`, `Voice`, `File` kiểu `InputFile`.

**Trước (v1.x):**

```csharp
await bot.SendVoiceAsync(chatId, voiceUrl: "https://example.com/audio.aac");
await bot.SendFileAsync(chatId, fileUrl: "https://example.com/doc.pdf", fileName: "doc.pdf");

var photoReq = new SendPhotoRequest { ChatId = chatId, PhotoFile = InputFile.FromFile("./a.jpg") };
var voiceReq = new SendVoiceRequest { ChatId = chatId, VoiceUrl = "https://example.com/audio.aac" };
var fileReq = new SendFileRequest { ChatId = chatId, FileUrl = "https://example.com/doc.pdf" };
```

**Sau (v2.0.0):**

```csharp
await bot.SendVoice(chatId, voice: "https://example.com/audio.aac");
await bot.SendFile(chatId, file: new Uri("https://example.com/doc.pdf"), fileName: "doc.pdf");

// Hỗ trợ thêm InputFile.FromUri, InputFile.FromFileId, InputFile.FromString:
await bot.SendPhoto(chatId, InputFile.FromFileId("existing-photo-id"));

var photoReq = new SendPhotoRequest { ChatId = chatId, Photo = InputFile.FromFile("./a.jpg") };
var voiceReq = new SendVoiceRequest { ChatId = chatId, Voice = InputFile.FromUri("https://example.com/audio.aac") };
var fileReq = new SendFileRequest { ChatId = chatId, File = "https://example.com/doc.pdf" };
```

#### 6. `IZaloBotClient`, `ZaloBotClient` & `ZaloBotClientOptions`

- **Constructor `ZaloBotClient`**: chèn tham số `CancellationToken cancellationToken = default` **trước** `TimeProvider? timeProvider = default` ở cả hai constructor. Nếu code cũ truyền `timeProvider` theo **vị trí (positional)**, trình biên dịch sẽ báo lỗi chuyển đổi từ `TimeProvider` sang `CancellationToken` — hãy đổi sang named argument `timeProvider: ...`.
- **Thuộc tính & phương thức mới**:
  - `ZaloBotClientOptions.LocalBotServer` (`bool`) và `ZaloBotClientOptions.BotId` (`long?`, tách phần số trước `:` trong token).
  - `IZaloBotClient.LocalBotServer`, `IZaloBotClient.BotId`, `IZaloBotClient.GlobalCancelToken`, `IZaloBotClient.ExceptionsParser` (`IExceptionParser`), và `IZaloBotClient.TestApi(CancellationToken)`.
  - Nếu bạn tự viết mock/fake implement `IZaloBotClient` trong test của dự án, hãy bổ sung các thành viên mới này.

**Trước (v1.x):**

```csharp
var client = new ZaloBotClient(options, httpClient, fakeTimeProvider);
```

**Sau (v2.0.0):**

```csharp
var client = new ZaloBotClient(options, httpClient, timeProvider: fakeTimeProvider);
// hoặc truyền thêm GlobalCancelToken:
var clientWithCancel = new ZaloBotClient(options, httpClient, appStoppingToken, fakeTimeProvider);

bool isTokenValid = await client.TestApi(ct);
```

#### 7. Nếu nâng cấp từ `v1.0.x` (bỏ qua `v1.1.0`)

`TestWebhook` (trước đây là `TestWebhookAsync` ở `v1.0.x`) trả về `WebhookVerification` (`{ Ok, Url, Outcome, Hint }`) thay vì `bool`:

```csharp
WebhookVerification verification = await bot.TestWebhook(ct);
if (verification.Ok != true)
{
    Console.WriteLine($"{verification.Outcome}: {verification.Hint}");
}
```

#### Danh sách kiểm tra sau nâng cấp

- [ ] Cập nhật package `Zalo.Bot` lên `2.0.0`.
- [ ] Thay mọi `using Zalo.Bot.Errors;` → `using Zalo.Bot.Exceptions;`.
- [ ] Thêm `using Zalo.Bot.Types.Enums;` ở các file dùng `ContentType`, `ChatAction`, `FileType`; đổi `ChatAction` string sang enum `ChatAction.Typing` / `ChatAction.UploadPhoto`.
- [ ] Đổi `Update.UpdateId` → `Update.Id`.
- [ ] Bỏ `Async` khỏi 12 API method và `DropPendingUpdates` (giữ `ReceiveAsync`, `IUpdateHandler.*Async`, `ZaloBotLoginClient.*Async`).
- [ ] Kiểm tra named args `fileUrl:` / `voiceUrl:` và `SendPhotoRequest` / `SendVoiceRequest` / `SendFileRequest`.
- [ ] Kiểm tra lời gọi constructor `ZaloBotClient` có truyền `TimeProvider` theo vị trí và các lớp implement `IZaloBotClient`.
- [ ] Chạy `dotnet build` và `dotnet test` để xác nhận 0 lỗi, 0 cảnh báo.

---

## Phần 2: Prompt nâng cấp tự động cho AI Coding Agent

Sao chép nguyên khối prompt dưới đây và dán vào AI coding agent (Claude Code, Cursor, Codex, Antigravity, GitHub Copilot, ...) đang mở repository của bạn:

```text
Hãy nâng cấp dự án .NET hiện tại từ Zalo.Bot v1.x lên Zalo.Bot v2.0.0 một cách cẩn thận và có kiểm chứng:

1. Cập nhật gói NuGet `Zalo.Bot` lên phiên bản `2.0.0` trong `.csproj` hoặc `Directory.Packages.props` (nếu dự án dùng Central Package Management). Không thêm phụ thuộc ngoài không cần thiết.

2. Di chuyển namespace lỗi:
   - Đổi toàn bộ `using Zalo.Bot.Errors;` (và tên đầy đủ `Zalo.Bot.Errors.*`) sang `Zalo.Bot.Exceptions`.
   - Lưu ý nếu có custom parser hoặc kiểm tra status code: `Zalo.Bot.Exceptions` có `IExceptionParser`, `DefaultExceptionParser`, và `RequestException.HttpStatusCode`.

3. Di chuyển enum sang `Zalo.Bot.Types.Enums`:
   - Thêm `using Zalo.Bot.Types.Enums;` tại mọi file sử dụng `ContentType`, `ChatAction`, hoặc `FileType`.
   - `ChatAction` giờ là `enum` (`ChatAction.Typing`, `ChatAction.UploadPhoto`) thay vì `static class` chứa `string`. Chuyển mọi giá trị chuỗi `"typing"` / `"upload_photo"` truyền vào `SendChatAction` hoặc `SendChatActionRequest.Action` sang `ChatAction.Typing` / `ChatAction.UploadPhoto`.

4. Đổi tên thuộc tính `Update`:
   - Đổi toàn bộ `Update.UpdateId` thành `Update.Id`.

5. Bỏ hậu tố `Async` trên 12 API extension methods & `DropPendingUpdates`:
   - Đổi trên `IZaloBotClient` / `ZaloBotClient`:
     `GetMeAsync` -> `GetMe`, `GetUpdatesAsync` -> `GetUpdates`, `SendMessageAsync` -> `SendMessage`, `SendPhotoAsync` -> `SendPhoto`, `SendStickerAsync` -> `SendSticker`, `SendVoiceAsync` -> `SendVoice`, `SendFileAsync` -> `SendFile`, `SendChatActionAsync` -> `SendChatAction`, `SetWebhookAsync` -> `SetWebhook`, `TestWebhookAsync` -> `TestWebhook`, `DeleteWebhookAsync` -> `DeleteWebhook`, `GetWebhookInfoAsync` -> `GetWebhookInfo`, `DropPendingUpdatesAsync` -> `DropPendingUpdates`.
   - KHÔNG đổi tên các phương thức sau (vẫn giữ nguyên):
     - `ReceiveAsync` (gồm cả `ReceiveAsync<TUpdateHandler>()`) và `StartReceiving`
     - `IUpdateHandler.HandleUpdateAsync` và `IUpdateHandler.HandleErrorAsync`
     - `ZaloBotLoginClient.RequestLoginAsync`, `ZaloBotLoginClient.WaitForLoginAsync`, `ZaloBotLoginClient.LoginAsync`

6. Cập nhật `InputFile` và các request gửi media:
   - `SendPhoto`, `SendVoice`, `SendFile` nhận `InputFile` (`InputFileUrl`, `InputFileStream`, `InputFileId`; chuyển đổi ngầm `string` / `Uri` / `Stream` vẫn hoạt động cho tham số theo vị trí).
   - Nếu lời gọi dùng named argument `voiceUrl:` trên `SendVoice` hoặc `fileUrl:` trên `SendFile`, đổi thành `voice:` và `file:`.
   - Với các đối tượng request:
     - `SendPhotoRequest`: bỏ `PhotoFile`, dùng `Photo` kiểu `InputFile`.
     - `SendVoiceRequest`: bỏ `VoiceUrl`, dùng `Voice` kiểu `InputFile`.
     - `SendFileRequest`: bỏ `FileUrl`, dùng `File` kiểu `InputFile`.

7. Kiểm tra constructor `ZaloBotClient` và mock/fake `IZaloBotClient`:
   - Cả hai constructor của `ZaloBotClient` đã chèn `CancellationToken cancellationToken = default` trước `TimeProvider? timeProvider = default`. Nếu có lời gọi truyền `TimeProvider` theo vị trí (positional), sửa thành named argument `timeProvider: ...`.
   - Nếu trong repo/test có lớp tự implement `IZaloBotClient`, bổ sung các thành viên mới: `LocalBotServer`, `BotId`, `GlobalCancelToken`, `ExceptionsParser`, và `TestApi(CancellationToken)`.
   - Nếu nâng cấp từ `v1.0.x`, lưu ý `TestWebhook` trả về `WebhookVerification` (`{ Ok, Url, Outcome, Hint }`) thay vì `bool`.

8. Xác minh:
   - Chạy `dotnet build` và `dotnet test` trên toàn bộ solution.
   - Báo cáo rõ các file đã sửa, các lỗi biên dịch/test (nếu có) và kết quả kiểm thử cuối cùng.
```
