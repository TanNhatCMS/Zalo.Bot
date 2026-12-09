<!-- Source: https://bot.zapps.me/docs/apis/sendVoice/ (scraped 2026-12-09; upstream "Cập nhật lần cuối" ở đầu trang) -->

Cập nhật lần cuối: 18/11/2026

API cho phép Bot của bạn gửi tin nhắn thoại đến người dùng trong cuộc trò chuyện 1-1 hoặc vào nhóm.

- **URL**: `https://bot-api.zaloplatforms.com/bot${BOT_TOKEN}/sendVoice`
- **Method**: POST
- **Response Type**: application/json

#### Sample code

##### Nodejs

```js
const axios = require('axios'); 

const entrypoint = `https://bot-api.zaloplatforms.com/bot${BOT_TOKEN}/sendVoice`;
const response = await axios.post(entrypoint, { chat_id: 'abc.xyz', voice_url: 'https://example.com/audio.aac'});
```

##### cURL

```bash
curl -X POST "https://bot-api.zaloplatforms.com/bot<BOT_TOKEN>/sendVoice" \
  -H "Content-Type: application/json" \
  -d '{
    "chat_id": "abc.xyz",
    "voice_url": "https://example.com/audio.aac"
  }'

# Hoặc tải tệp âm thanh lên trực tiếp
curl -X POST "https://bot-api.zaloplatforms.com/bot<BOT_TOKEN>/sendVoice" \
  -F "chat_id=abc.xyz" \
  -F "voice=@/path/to/audio.aac"
```

### Parameters

| Trường | Kiểu dữ liệu | Bắt buộc | Mô tả |
|---|---|---|---|
| `chat_id` | String | true | ID của người nhận hoặc ID của nhóm |
| `voice_url` | String | true* | Đường dẫn HTTPS tới tệp âm thanh sẽ được gửi, có phần mở rộng `.aac`. Bắt buộc nếu không tải tệp lên qua `multipart/form-data` |
| `voice` | File | true* | Nội dung tệp âm thanh `.aac`, chỉ dùng khi gửi bằng `multipart/form-data` (tệp phải nằm trong trường tên `voice`). Bắt buộc nếu không truyền `voice_url` |

\* Phải truyền **đúng một** trong hai: `voice_url` hoặc `voice`. Nếu truyền cả hai hoặc không truyền cái nào, yêu cầu sẽ bị từ chối.

Lưu ý

Tin nhắn thoại chỉ gồm tệp âm thanh, không kèm chú thích (caption). Chỉ hỗ trợ tệp âm thanh AAC (`.aac`), tối đa **16MB**. `voice_url` phải là đường dẫn HTTPS công khai (cổng mặc định), trỏ trực tiếp tới tệp. Đường dẫn không hợp lệ sẽ bị từ chối.

Khi tệp không hợp lệ, phản hồi trả về mã `428`. Chi tiết nằm trong trường `description`.

Giới hạn

Mỗi lần gọi `sendVoice` được tính vào hạn mức tin nhắn hàng tháng của Bot.

### Sample response

```json
{
  "ok": true,
  "result": {
    "message_id": "82599fa32f56d00e8941",
    "date": 1749632637199
  }
}
```

---

[Trước](/docs/apis/sendSticker.md) | [Kế tiếp](/docs/apis/sendFile.md)
