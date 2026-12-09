# Changelog

Mọi thay đổi đáng chú ý của **Zalo.Bot** được ghi lại tại đây theo định dạng [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) và quy tắc [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [1.1.0] - 2026-12-09

### Added
- **API `sendFile` (nâng tổng số lên 12 method)**: thêm `SendFileRequest`, 2 overload `SendFileAsync` (`fileUrl` và `InputFile`), các trường phản hồi `MessageType`, `FileName`, `FileSize`, `Caption` trên `Message` và `ZaloSdkPayloadMapper.ParseMessage`.
- **Hỗ trợ upload `multipart/form-data`**: thêm `InputFile` (`FromStream`, `FromBytes`, `FromFile`) an toàn khi retry (tua lại seekable stream qua `NonDisposingStream` không dispose stream của caller, buffer một lần cho non-seekable stream và đọc lười có cache cho `FromFile`), bổ sung overload `InputFile` cho `SendPhotoAsync`, `SendVoiceAsync` và `SendFileAsync`.
- **Mở rộng Webhook / `Update` theo tài liệu `7/12/2026`**: thêm `ContentType.File`, `ContentType.Link`, các thuộc tính `FileUrl`, `FileName`, `FileSize`, `LinkUrl`, `Title`, `Description`, `ThumbnailUrl` trên `Update`, và hỗ trợ `sticker_url` (giữ fallback `url`).
- **Bảng mã lỗi & outcome chính thức**: thêm `ZaloErrorCode` (đầy đủ 17 mã lỗi `400..503`), `WebhookOutcome` (7 giá trị chuẩn của `testWebhook`, gồm `webhook.err.unreachable`), và `WebhookInfo.UpdatedAt`.
- **Kiểm thử & tài liệu dự án**: thêm `MultipartUploadTests` (tổng 266 unit tests), cập nhật đồng bộ toàn bộ 23 trang tài liệu offline trong [`docs/`](docs/README.md) (`scraped 2026-12-09`, thêm `docs/apis/sendFile.md` và ảnh trong `docs/images/`), và bổ sung [`AGENTS.md`](AGENTS.md), [`CLAUDE.md`](CLAUDE.md), `CHANGELOG.md`.

### Changed
- **Breaking fix cho `TestWebhookAsync` / `TestWebhookRequest`**: đổi kiểu trả về từ `bool` sang `WebhookVerification` (`{ Ok, Url, Outcome, Hint }`) do API trả object thay vì boolean.
- **Phân loại mã lỗi HTTP (`ZaloSdkErrorTaxonomy`)**: phân loại `503` (hệ thống bảo trì) thành `ZaloErrorCategory.Retryable`, bổ sung các mã `410`, `422`–`426`, `428`, `431`–`433` vào `ZaloErrorCategory.NonRetryable`, cập nhật mô tả `403` (*Internal server error*) và `429` (*vượt hạn mức tháng*).
- **Validation & tài liệu gửi media**: kiểm tra cục bộ `caption <= 2000` (trên `SendPhotoAsync`, `SendFileAsync`) và `fileName <= 255` (trên `SendFileAsync`); gỡ bỏ chú thích lỗi thời *"chỉ hỗ trợ chat 1-1"* ở `SendVoiceRequest`/`SendVoiceAsync` vì API đã hỗ trợ chat nhóm.
- Đồng bộ [`README.md`](README.md), [`src/Zalo.Bot/README.md`](src/Zalo.Bot/README.md), [`src/Zalo.Bot/Zalo.Bot.csproj`](src/Zalo.Bot/Zalo.Bot.csproj) lên **12 methods** và cập nhật `VersionPrefix` lên `1.1.0`.
- Cập nhật workflow [`.github/workflows/nuget.yml`](.github/workflows/nuget.yml) để upload đè asset (`--clobber`) khi GitHub Release cho tag đã tồn tại.

### Fixed
- `DeleteWebhookAsync` xử lý đúng response dạng object `{"url": "", "updated_at": ...}` của API `deleteWebhook` thay vì luôn trả `false`.
- Sửa thứ tự suy luận fallback trong `ZaloSdkPayloadMapper.ParseUpdate` để tin nhắn `file`/`link` thiếu `message_type` nhưng có `caption` (kể cả `""`) không bị phân loại nhầm thành `ContentType.Text`.
- Sửa `ZaloSdkHttpSender.SerializeRequest` thông qua `IAuditableRequest.ToAuditRequestJson()` để không gọi trùng `ToHttpContent()` và không serialize nhầm request `multipart/form-data`.

## [1.0.4] - 2026-12-09

### Changed
- Cập nhật `VersionPrefix` lên `1.0.4` và ghim `.NET SDK` trong `global.json` lên `11.0.101`.
- Cập nhật dependencies kiểm thử & CI: `Microsoft.NET.Test.Sdk` (`18.13.0`), `NUnit3TestAdapter` (`6.4.0`), `danielpalme/reportgenerator-github-action` (`v5.6.3`).

## [1.0.3] - 2026-11-23

### Changed
- Chuyển target framework sang `.NET 11` (`net11.0`), gỡ tài liệu nội bộ không liên quan SDK.
- Cập nhật `coverlet.collector` (`10.1.1`), `Microsoft.NET.Test.Sdk` (`18.12.0`).

## [1.0.2] - 2026-11-09

### Added
- Thêm `ZaloBotLoginClient` hỗ trợ luồng đăng nhập QR lấy Bot Token (`request-login` + polling `get-login-status`) kèm sơ đồ `src/Zalo.Bot/docs/qr-login-flow.svg`.
- Cấu hình workflow phát hành gói NuGet lên GitHub Packages.

## [1.0.1] - 2026-11-09

### Changed
- Di chuyển tài liệu offline từ `src/Zalo.Bot/docs` ra [`docs/`](docs/README.md) ở thư mục gốc.

### Fixed
- Đồng bộ parser `getUpdates` và `webhook` theo bản cập nhật `22/10/2026`: `getUpdates` nhận `result` dạng single event object, bổ sung `photo_url`, `message_type`, `chat_type`, `is_bot`.

## [1.0.0] - 2026-11-09

### Changed
- **Breaking**: Đổi tên gói, namespace, assembly và thư mục từ `ZaloBot.Sdk` sang `Zalo.Bot`.
- Chuyển giấy phép sang MIT thuần kèm `NOTICE` và `LICENSE-Telegram.Bot.txt`.

[Unreleased]: https://github.com/TanNhatCMS/Zalo.Bot/compare/v1.1.0...HEAD
[1.1.0]: https://github.com/TanNhatCMS/Zalo.Bot/compare/v1.0.4...v1.1.0
[1.0.4]: https://github.com/TanNhatCMS/Zalo.Bot/compare/v1.0.3...v1.0.4
[1.0.3]: https://github.com/TanNhatCMS/Zalo.Bot/compare/v1.0.2...v1.0.3
[1.0.2]: https://github.com/TanNhatCMS/Zalo.Bot/compare/v1.0.1...v1.0.2
[1.0.1]: https://github.com/TanNhatCMS/Zalo.Bot/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/TanNhatCMS/Zalo.Bot/releases/tag/v1.0.0
