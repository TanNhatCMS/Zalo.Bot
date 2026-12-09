# Systems Integration Tests (`Zalo.Bot.Tests.Integ`)

Bộ kiểm thử tích hợp bán tự động dùng để chạy trực tiếp với **Zalo Bot Platform** (`https://bot-api.zaloplatforms.com`), thiết kế theo mô hình `Telegram.Bot.Tests.Integ`.

- Khi **chưa cấu hình** `ApiToken` (ví dụ trên CI hoặc máy dev chưa gắn bot test), toàn bộ test tích hợp sẽ **tự động skip sạch** để `dotnet test Zalo.Bot.slnx` không bị fail.
- Khi **đã cấu hình** `ApiToken`, các collection chạy tuần tự (`DisableTestParallelization = true`), gửi thông báo bắt đầu/kết thúc vào `TestChatId`, và chờ người kiểm thử tương tác (tối đa 2 phút) ở các test có trait `Category=Interactive`.

## Cấu hình môi trường test

Sao chép `appsettings.json` thành `appsettings.Development.json` (file này đã nằm trong `.gitignore`, **không bao giờ commit token thật**), hoặc truyền biến môi trường với tiền tố `ZaloBot_`:

```bash
cp appsettings.json appsettings.Development.json
```

### Cấu hình bắt buộc

- `ApiToken` (`ZaloBot_ApiToken`): Bot Access Token lấy từ Zalo Bot Creator (dạng `12345689:abc-xyz`).

### Cấu hình tùy chọn (giúp chạy nhanh hơn, ít thao tác tay)

| Key JSON | Biến môi trường | Mô tả |
| -------- | --------------- | ----- |
| `TestChatId` | `ZaloBot_TestChatId` | ID người dùng hoặc nhóm nhận kết quả test. Nếu bỏ trống, test runner sẽ đợi tối đa 2 phút để bạn gửi `/test` tới bot. |
| `GroupChatId` | `ZaloBot_GroupChatId` | ID nhóm dùng cho test gửi tin nhắn nhóm (Beta). |
| `AllowedUserIds` | `ZaloBot_AllowedUserIds` | Danh sách `from.id` hợp lệ (biến môi trường phân tách bởi dấu `,`). Bỏ trống = chấp nhận mọi người gửi. |
| `WebhookUrl` | `ZaloBot_WebhookUrl` | URL HTTPS công khai để test `setWebhook` / `testWebhook` (luôn `deleteWebhook` sau test để không chặn `getUpdates`). |
| `WebhookSecretToken` | `ZaloBot_WebhookSecretToken` | Secret token `8–256` ký tự cho `setWebhook`. |
| `StickerId` | `ZaloBot_StickerId` | Sticker ID hợp lệ trên Zalo để test `sendSticker`. |
| `SamplePhotoUrl` | `ZaloBot_SamplePhotoUrl` | Public HTTPS URL ảnh JPEG/PNG/WebP (≤ 2MB) để test `sendPhoto` qua URL. |
| `SampleVoiceUrl` | `ZaloBot_SampleVoiceUrl` | Public HTTPS URL file `.aac` (≤ 16MB) để test `sendVoice` qua URL. |
| `SampleFileUrl` | `ZaloBot_SampleFileUrl` | Public HTTPS URL file (≤ 20MB) để test `sendFile` qua URL. |
| `RetryCount` | `ZaloBot_RetryCount` | Số lần retry tối đa khi gặp `429 RateLimited` (mặc định `3`). |
| `DefaultRetryTimeout` | `ZaloBot_DefaultRetryTimeout` | Thời gian chờ (giây) giữa các lần retry `429` (mặc định `30`). |

## Cách chạy

Chạy toàn bộ integration tests:

```bash
dotnet test tests/Zalo.Bot.Tests.Integ/Zalo.Bot.Tests.Integ.csproj -c Release
```

Chỉ chạy các test không cần tương tác thủ công (`Category!=Interactive`):

```bash
dotnet test tests/Zalo.Bot.Tests.Integ/Zalo.Bot.Tests.Integ.csproj -c Release --filter "Category!=Interactive"
```

Truyền token qua biến môi trường (PowerShell):

```powershell
$env:ZaloBot_ApiToken = "12345689:abc-xyz"
$env:ZaloBot_TestChatId = "your-user-or-group-id"
dotnet test tests/Zalo.Bot.Tests.Integ/Zalo.Bot.Tests.Integ.csproj -c Release --filter "Category!=Interactive"
```
