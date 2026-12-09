<!-- Source: https://bot.zapps.me/docs/error-code/ (scraped 2026-12-09; upstream "Cập nhật lần cuối" ở đầu trang) -->

Cập nhật lần cuối: 14/10/2026

Bảng mô tả mã lỗi có thể phát sinh khi sử dụng các APIs của hệ thống. Với các trường hợp lỗi, vui lòng tham khảo thông tin trong trường `description` trong dữ liệu nhận được để biết thêm chi tiết.

| Mã lỗi | Ý nghĩa |
|---|---|
| 400 | Bad request - Thiếu tham số bắt buộc hoặc tham số không hợp lệ |
| 401 | Unauthorized - Token đã hết hạn hoặc không hợp lệ |
| 403 | Internal server error - Lỗi hệ thống, vui lòng thử lại sau |
| 404 | Not found - Sai đường dẫn hoặc tên API không hợp lệ |
| 408 | Request timeout - `getUpdates` không nhận được sự kiện mới trong thời gian chờ |
| 410 | `chat_id` không hợp lệ |
| 422 | Bot không được phép gửi tin nhắn tới `chat_id` này |
| 423 | Nội dung tin nhắn chứa từ ngữ nhạy cảm hoặc bị cấm |
| 424 | Hình ảnh không hợp lệ (`sendPhoto`) |
| 425 | Sticker không hợp lệ (`sendSticker`) |
| 426 | Vượt quá số lần gọi `testWebhook` cho phép trong ngày |
| 428 | Tệp âm thanh không hợp lệ (`sendVoice`) |
| 429 | Quota exceeded - Vượt quá hạn mức tin nhắn hàng tháng của Bot |
| 431 | `file_url` không hợp lệ (`sendFile`) |
| 432 | Định dạng tệp không được hỗ trợ (`sendFile`) |
| 433 | Tệp vượt quá kích thước cho phép (`sendFile`) |
| 503 | Hệ thống đang bảo trì, vui lòng thử lại sau |

---

[Trước](/docs/build-bot-interaction-with-group.md) | [Kế tiếp](/docs/terms.md)
