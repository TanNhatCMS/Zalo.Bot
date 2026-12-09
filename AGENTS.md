# AGENTS.md

Hướng dẫn làm việc trong repository **Zalo.Bot** dành cho contributor và AI coding agents.

## Tổng quan dự án

- **Zalo.Bot**: Thư viện .NET (`.NET 11` / `net11.0`) gọi **Zalo Bot API** (**12 method** chính thức) kèm **QR Login** (`ZaloBotLoginClient`).
- **Zero NuGet dependencies**: [`src/Zalo.Bot/Zalo.Bot.csproj`](src/Zalo.Bot/Zalo.Bot.csproj) chỉ dùng `System.Text.Json` và `HttpClient` có sẵn trong shared framework.
- **Compiler & analyzer**: [`Directory.Build.props`](Directory.Build.props) bật `TreatWarningsAsErrors=true`, `Nullable=enable`, `ImplicitUsings=enable`. Mọi public API mới phải có XML doc rõ ràng và build không cảnh báo.

## Cấu trúc repository

- [`src/Zalo.Bot/`](src/Zalo.Bot/) — Mã nguồn thư viện SDK (`IZaloBotClient`, `ZaloBotClient`, `ZaloBotLoginClient`, `Requests/`, `Types/`, `Errors/`, `Internal/`, `Polling/`, `Serialization/`).
- [`tests/Zalo.Bot.UnitTests/`](tests/Zalo.Bot.UnitTests/) — Unit tests (NUnit + Shouldly + `FakeHttpMessageHandler`, không gọi mạng thật).
- [`docs/README.md`](docs/README.md) — Bản sao offline toàn bộ 23 trang tài liệu chính thức từ `https://bot.zapps.me/docs/` (cập nhật `2026-12-09`, gồm 12 API method và hướng dẫn webhook/lỗi).
- [`README.md`](README.md) — Giới thiệu nhanh, cài đặt, ví dụ và tham chiếu tổng quan.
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

1. **Quy ước API (`ApiConventionsTests`)**:
   - Tên method trên URL **phân biệt hoa/thường** (`getMe`, `getUpdates`, `sendMessage`, `sendPhoto`, `sendSticker`, `sendVoice`, `sendFile`, `sendChatAction`, `setWebhook`, `testWebhook`, `deleteWebhook`, `getWebhookInfo`).
   - Dùng `GET` cho API truy xuất (`getMe`, `getWebhookInfo`) và `POST` cho các API còn lại.
2. **Serialization & `multipart/form-data`**:
   - JSON dùng `JsonBotAPI.Options` (`SnakeCaseLower`, bỏ qua giá trị mặc định).
   - `sendPhoto`, `sendVoice`, `sendFile` hỗ trợ cả JSON (URL) lẫn `multipart/form-data` qua [`InputFile`](src/Zalo.Bot/Types/InputFile.cs) (`FromFile`, `FromStream`, `FromBytes`).
   - Upload multipart phải an toàn khi retry: không dispose `Stream` có thể seek của caller và buffer `Stream` không seekable một lần; request cần triển khai `IAuditableRequest.ToAuditRequestJson()` trả `null` cho multipart/parameterless để không gọi trùng `ToHttpContent()`.
3. **Parse phòng thủ (`ZaloSdkPayloadMapper`)**:
   - Payload lạ từ webhook/`getUpdates` không bao giờ ném ngoại lệ — fallback về `ContentType.Unknown`.
   - Khi thiếu `message_type`, kiểm tra `photo`, `file`, `link`, `voice_url`, `sticker`/`sticker_url`, `action` **trước** nhánh `text` để không phân loại nhầm tin nhắn file/link có `caption`.
   - Ưu tiên `sticker_url` (schema `7/12/2026`) và fallback về `url`.
4. **Phân loại 17 mã lỗi (`ZaloErrorCode`, `ZaloSdkErrorTaxonomy`)**:
   - `401` → `Token` (`ZaloBotTokenException`, không retry).
   - `403` → `ServerRetry` (`ApiRequestException`, retry 1 lần).
   - `408`, `429`, `503` → `Retryable` (`ZaloBotRetryableException`, backoff).
   - `400`, `404`, `410`, `422`–`426`, `428`, `431`–`433` → `NonRetryable` (`ApiRequestException`, fail fast).
5. **Vệ sinh access token (`TokenSanitizer`)**:
   - Token chỉ xuất hiện trong URL request; mọi thông điệp exception, `BodyExcerpt` của `InvalidJsonException` và `RequestJson`/`RawJson` phải đảm bảo không rò rỉ token.

## Quy trình cập nhật

- Đối chiếu tài liệu gốc trong [`docs/`](docs/README.md) trước khi sửa contract/validation; khi trang `https://bot.zapps.me/docs/` cập nhật, đồng bộ `docs/` trước (kiểm tra bằng `tinyfish` và tránh SSR fallback ở khối code mẫu).
- Khi thay đổi public API hoặc hành vi SDK, cập nhật đồng bộ [`CHANGELOG.md`](CHANGELOG.md) (mục `[Unreleased]`), [`README.md`](README.md), [`src/Zalo.Bot/README.md`](src/Zalo.Bot/README.md) và unit tests tương ứng.
