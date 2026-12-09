# Zalo Bot API — offline docs (scraped)

Bản sao offline toàn bộ tài liệu chính thức tại <https://bot.zapps.me/docs/>
(scraped 2026-12-09; mỗi file ghi URL gốc ở dòng comment đầu — upstream "Cập nhật lần cuối" nằm ngay sau đó trong thân trang).

Dành cho AI + dev khi làm việc với `Zalo.Bot` mà không cần mạng. Nội dung là
verbatim tiếng Việt từ trang chính thức (tiêu đề, bảng tham số, sample request/response,
mã lỗi, mã outcome webhook), kèm tài nguyên ảnh local trong [`images/`](images/)
(`zbot-creator_qrcode.jpg`, `myclaw-bot.png`, `img_a.png`).

## Mục lục (theo đúng thứ tự sidebar upstream)

### Cơ bản

| File | Nội dung |
| ---- | -------- |
| [index.md](index.md) | Giới thiệu Zalo Bot Platform |
| [create-bot.md](create-bot.md) | Tạo bot qua Zalo Bot Creator (OA → Tạo bot → nhận Token qua tin nhắn Zalo; kèm `images/zbot-creator_qrcode.jpg`) |
| [authorize.md](authorize.md) | Bot Token: dạng `12345689:abc-xyz`, không hết hạn tới khi reset |
| [call-api.md](call-api.md) | Quy ước gọi API: URL `https://bot-api.zaloplatforms.com/bot{token}/{method}`, GET/POST, truyền tham số (`query string`, `form-urlencoded`, `application/json`, `multipart/form-data` chỉ dùng cho `sendPhoto`/`sendVoice`/`sendFile`), wrapper response `{ok, result, description, error_code}` |

### API methods (12)

| File | Method | Ghi chú |
| ---- | ------ | ------- |
| [apis/getMe.md](apis/getMe.md) | `getMe` | Kiểm tra token, trả `{id, account_name, account_type, can_join_groups}` |
| [apis/getUpdates.md](apis/getUpdates.md) | `getUpdates` | Long polling; không chạy khi đã set webhook; `timeout` (s, default 30) |
| [apis/setWebhook.md](apis/setWebhook.md) | `setWebhook` | `url` HTTPS công khai + `secret_token` 8–256 ký tự; response kèm `verification` (outcome như `testWebhook`) |
| [apis/testWebhook.md](apis/testWebhook.md) | `testWebhook` | Tự chẩn đoán webhook; 7 `outcome` (`webhook.ok`, `webhook.http.403/404/5xx/other`, `webhook.err.tls`, `webhook.err.unreachable`); rate-limit mỗi ngày (`error_code`: `426`) |
| [apis/deleteWebhook.md](apis/deleteWebhook.md) | `deleteWebhook` | Xóa webhook để quay lại `getUpdates` |
| [apis/getWebhookInfo.md](apis/getWebhookInfo.md) | `getWebhookInfo` | Trạng thái webhook hiện tại |
| [apis/sendMessage.md](apis/sendMessage.md) | `sendMessage` | `chat_id`, `text` 1–2000, `parse_mode` (`markdown`/`html`), `text_styles` (style runs, offset UTF-16); tính vào hạn mức tháng |
| [apis/sendPhoto.md](apis/sendPhoto.md) | `sendPhoto` | Gửi ảnh (1-1 hoặc nhóm) qua `photo` URL (≤2MB) hoặc `multipart/form-data` upload (≤10MB); JPEG/PNG/WebP; `caption` tùy chọn; lỗi `424` |
| [apis/sendSticker.md](apis/sendSticker.md) | `sendSticker` | `sticker` id từ https://stickers.zaloapp.com/; tính vào hạn mức tháng |
| [apis/sendVoice.md](apis/sendVoice.md) | `sendVoice` | Gửi tin nhắn thoại `.aac` (≤16MB, 1-1 hoặc nhóm) qua `voice_url` (HTTPS) hoặc `multipart/form-data` field `voice`; không hỗ trợ caption; lỗi `428` |
| [apis/sendFile.md](apis/sendFile.md) | `sendFile` | Gửi tệp (1-1 hoặc nhóm) qua `file_url` (≤20MB) hoặc `multipart/form-data` field `file` (≤50MB), `file_name` (≤255), `caption` (≤2000); hỗ trợ tài liệu/nén/ảnh/audio/video; lỗi `431`/`432`/`433` |
| [apis/sendChatAction.md](apis/sendChatAction.md) | `sendChatAction` | `action`: `typing`, `upload_photo` (sắp ra mắt) |

### Webhook & Best Practices

| File | Nội dung |
| ---- | -------- |
| [webhook.md](webhook.md) | Đặc tả webhook: header `X-Bot-Api-Secret-Token`, `event_name` (`message.text/image/sticker/voice/file/link/unsupported.received`), bảng `message` (`CHAT_LINK`, `sticker_url`, `file_url`/`file_name`/`file_size`, `link_url`/`title`/`description`/`thumbnail_url`/`caption`), sample payload |
| [build-personal-assistant-with-open-claw.md](build-personal-assistant-with-open-claw.md) | Plugin OpenClaw (trợ lý AI cá nhân My ClawBot; kèm `images/myclaw-bot.png`) |
| [build-your-bot.md](build-your-bot.md) | Hướng dẫn chatbot cơ bản với `getUpdates` (polling) — cho dev/local (Python & Nodejs) |
| [build-your-bot-with-webhook.md](build-your-bot-with-webhook.md) | Hướng dẫn chatbot với webhook — cho production (Python & Nodejs) |
| [build-bot-interaction-with-group.md](build-bot-interaction-with-group.md) | Bot trong nhóm (Beta): mời bot (kèm `images/img_a.png`), quote/mention, `chat.id` = id nhóm |

### Mã lỗi & Điều khoản

| File | Nội dung |
| ---- | -------- |
| [error-code.md](error-code.md) | Bảng mã lỗi HTTP/API: `400, 401, 403, 404, 408, 410, 422, 423, 424, 425, 426, 428, 429, 431, 432, 433, 503` |
| [terms.md](terms.md) | Điều khoản sử dụng Zalo Bot Platform (bản full dài, scraped verbatim) |

## Đối chiếu nhanh với SDK

Mỗi API method trên có request type tương ứng trong `src/Zalo.Bot/Requests/`
(`SendMessageRequest.cs` → `apis/sendMessage.md`, ...) và extension method trong
`ZaloBotClientExtensions.ApiMethods.cs` — bảng mapping đầy đủ ở [../src/Zalo.Bot/README.md](../src/Zalo.Bot/README.md#api-methods-all-of-them).
