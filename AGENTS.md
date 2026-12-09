# AGENTS.md

Hướng dẫn làm việc trong repository **Zalo.Bot** dành cho contributor và AI coding agents.

## Tổng quan dự án

- **Zalo.Bot**: Thư viện .NET (`.NET 11` / `net11.0`) gọi **Zalo Bot API** (**12 method** chính thức) kèm **QR Login** (`ZaloBotLoginClient`).
- **Zero NuGet dependencies**: [`src/Zalo.Bot/Zalo.Bot.csproj`](src/Zalo.Bot/Zalo.Bot.csproj) chỉ dùng `System.Text.Json` và `HttpClient` có sẵn trong shared framework, kèm `JsonBotSerializerContext` hỗ trợ source-generation (AOT/trimming).
- **Compiler & analyzer**: [`Directory.Build.props`](Directory.Build.props) bật `TreatWarningsAsErrors=true`, `Nullable=enable`, `ImplicitUsings=enable`, `EnableNETAnalyzers=true`, `AnalysisMode=AllEnabledByDefault`, `AnalysisLevel=latest-recommended`, `EnforceCodeStyleInBuild=true`, và [`src/Zalo.Bot/Zalo.Bot.csproj`](src/Zalo.Bot/Zalo.Bot.csproj) bật `GenerateDocumentationFile=true`. Mọi public API mới phải có XML doc rõ ràng và build không cảnh báo.

## Cấu trúc repository

- [`src/Zalo.Bot/`](src/Zalo.Bot/) — Mã nguồn thư viện SDK (`IZaloBotClient`, `ZaloBotClient`, `ZaloBotClientOptions`, `ZaloBotLoginClient`, `Args/`, `Exceptions/`, `Extensions/`, `Requests/`, `Types/` gồm `Enums/` và `InputFiles/`, `Internal/`, `Polling/`, `Serialization/`).
- [`tests/Zalo.Bot.UnitTests/`](tests/Zalo.Bot.UnitTests/) — Unit tests (**xUnit** với `FakeHttpMessageHandler` và `MockZaloBotClient`, không gọi mạng thật), tổ chức theo mô hình `Telegram.Bot.Tests.Unit` (`BaseUrlTests`, `BotIdTests`, `ChatIdTests`, `HttpContentTests`, `Polling/*`, `Serialization/*`, `EnumConverter/*`, `Requests/*`, `Exceptions/*`).
- [`docs/README.md`](docs/README.md) — Bản sao offline toàn bộ 23 trang tài liệu chính thức từ `https://bot.zapps.me/docs/` (cập nhật `2026-12-09`, gồm 12 API method và hướng dẫn webhook/lỗi).
- [`README.md`](README.md) — Giới thiệu nhanh, cài đặt, ví dụ và tham chiếu tổng quan.
- [`UPGRADING.md`](UPGRADING.md) — Hướng dẫn nâng cấp `v1.x → v2.0.0` cho lập trình viên và prompt nâng cấp cho AI coding agent.
- [`src/Zalo.Bot/README.md`](src/Zalo.Bot/README.md) — Tài liệu SDK chi tiết (wire contract, `multipart/form-data`, polling, bảng 17 mã lỗi, QR login).
- [`CHANGELOG.md`](CHANGELOG.md) — Lịch sử thay đổi theo phiên bản.
- [`Directory.Build.props`](Directory.Build.props) & [`global.json`](global.json) — Cấu hình target `net11.0` và phiên bản `.NET SDK` (`11.0.101`).

## Build & kiểm thử

```bash
dotnet build Zalo.Bot.slnx -c Release
dotnet test Zalo.Bot.slnx -c Release --no-build
```

> Lưu ý: Nếu máy cục bộ chỉ cài `.NET SDK 11.0.100` (trong khi [`global.json`](global.json) ghim `11.0.101`), không sửa `global.json`; có thể chạy hai lệnh trên từ thư mục ngoài repo (ví dụ `$env:TEMP`) trỏ đường dẫn tuyệt đối tới `Zalo.Bot.slnx`.

## Quy ước kỹ thuật cốt lõi

1. **Quy ước API ([`Serialization/MethodNameTests.cs`](tests/Zalo.Bot.UnitTests/Serialization/MethodNameTests.cs))**:
   - Tên method trên URL **phân biệt hoa/thường** (`getMe`, `getUpdates`, `sendMessage`, `sendPhoto`, `sendSticker`, `sendVoice`, `sendFile`, `sendChatAction`, `setWebhook`, `testWebhook`, `deleteWebhook`, `getWebhookInfo`).
   - Dùng `GET` cho API truy xuất (`getMe`, `getWebhookInfo`) và `POST` cho các API còn lại.
   - Extension methods cho 12 API method và `DropPendingUpdates` dùng tên không có hậu tố `Async` (`GetMe`, `GetUpdates`, `SendMessage`, `SendPhoto`, `SendSticker`, `SendVoice`, `SendFile`, `SendChatAction`, `SetWebhook`, `TestWebhook`, `DeleteWebhook`, `GetWebhookInfo`, `DropPendingUpdates`); giữ `ReceiveAsync` (gồm `ReceiveAsync<TUpdateHandler>()`) và `StartReceiving` (gồm `StartReceiving<TUpdateHandler>()`).
   - `ZaloBotClientOptions` có `LocalBotServer` và `BotId` (`long?`); `IZaloBotClient`/`ZaloBotClient` có `LocalBotServer`, `BotId`, `GlobalCancelToken`, `ExceptionsParser` (`IExceptionParser`), và `TestApi(CancellationToken)`.
   - `SendChatAction` dùng enum `ChatAction` (`Zalo.Bot.Types.Enums`: `ChatAction.Typing`, `ChatAction.UploadPhoto`).
2. **Serialization & `multipart/form-data`**:
   - JSON dùng `JsonBotAPI.Options` (`SnakeCaseLower`, `WhenWritingDefault`, `AllowReadingFromString`, kèm fallback `JsonBotSerializerContext.Default`); `EnumConverter<TEnum>` và `InputFileConverter` xử lý enum (`ChatAction`, `FileType`) và `InputFile` (`InputFileUrl`/`InputFileId`); `IRequest.IsWebhookResponse` bị bỏ qua khi serialize JSON.
   - `sendPhoto`, `sendVoice`, `sendFile` dùng `FileRequestBase<TResponse>` hỗ trợ cả JSON (`InputFileUrl`, `InputFileId`) lẫn `multipart/form-data` (`InputFileStream`) qua [`InputFile`](src/Zalo.Bot/Types/InputFiles/InputFile.cs) (`FromUri`, `FromStream`, `FromBytes`, `FromFile`, `FromFileId`, `FromString`, và implicit `string`/`Uri`/`Stream`).
   - Upload multipart phải an toàn khi retry: không dispose `Stream` có thể seek của caller và buffer `Stream` không seekable một lần; request cần triển khai `IAuditableRequest.ToAuditRequestJson()` trả `null` cho multipart/parameterless để không gọi trùng `ToHttpContent()`.
3. **Parse phòng thủ (`ZaloSdkPayloadMapper`)**:
   - `Update.Id` ánh xạ từ `update_id`; payload lạ từ webhook/`getUpdates` không bao giờ ném ngoại lệ — fallback về `ContentType.Unknown` (`Zalo.Bot.Types.Enums`).
   - Khi thiếu `message_type`, kiểm tra `photo`, `file`, `link`, `voice_url`, `sticker`/`sticker_url`, `action` **trước** nhánh `text` để không phân loại nhầm tin nhắn file/link có `caption`.
   - Ưu tiên `sticker_url` (schema `7/12/2026`) và fallback về `url`.
4. **Phân loại 17 mã lỗi (`Zalo.Bot.Exceptions`: `ZaloErrorCode`, `ZaloSdkErrorTaxonomy`, `IExceptionParser`, `DefaultExceptionParser`, `RequestException.HttpStatusCode`)**:
   - `ZaloSdkHttpSender` ủy quyền tạo exception cuối cùng cho `ExceptionsParser` (`DefaultExceptionParser`).
   - `401` → `Token` (`ZaloBotTokenException`, không retry).
   - `403` → `ServerRetry` (`ApiRequestException`, retry 1 lần).
   - `408`, `429`, `503` → `Retryable` (`ZaloBotRetryableException`, backoff).
   - `400`, `404`, `410`, `422`–`426`, `428`, `431`–`433` → `NonRetryable` (`ApiRequestException`, fail fast).
5. **Vệ sinh access token (`TokenSanitizer`)**:
   - Token chỉ xuất hiện trong URL request; mọi thông điệp exception, `BodyExcerpt` của `InvalidJsonException` và `RequestJson`/`RawJson` phải đảm bảo không rò rỉ token.

## Quy trình cập nhật

- Đối chiếu tài liệu gốc trong [`docs/`](docs/README.md) trước khi sửa contract/validation; khi trang `https://bot.zapps.me/docs/` cập nhật, đồng bộ `docs/` trước (kiểm tra bằng `tinyfish` và tránh SSR fallback ở khối code mẫu).
- Khi thay đổi public API hoặc hành vi SDK, cập nhật đồng bộ [`CHANGELOG.md`](CHANGELOG.md) (mục `[Unreleased]`), [`README.md`](README.md), [`src/Zalo.Bot/README.md`](src/Zalo.Bot/README.md) và unit tests tương ứng.
