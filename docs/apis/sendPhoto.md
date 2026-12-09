<!-- Source: https://bot.zapps.me/docs/apis/sendPhoto/ (scraped 2026-12-09; upstream "Cập nhật lần cuối" ở đầu trang) -->

Cập nhật lần cuối: 14/10/2026

API cho phép Bot của bạn gửi tin nhắn hình ảnh đến người dùng trong cuộc trò chuyện 1-1 hoặc vào nhóm.

Hình ảnh có thể được gửi theo hai cách: truyền đường dẫn hình ảnh trong `photo`, hoặc tải trực tiếp tệp hình ảnh lên bằng `multipart/form-data`.

- **URL**: `https://bot-api.zaloplatforms.com/bot${BOT_TOKEN}/sendPhoto`
- **Method**: POST
- **Response Type**: application/json

#### Sample code

##### Nodejs

```js
const axios = require('axios');

const entrypoint = `https://bot-api.zaloplatforms.com/bot${BOT_TOKEN}/sendPhoto`;
const response = await axios.post(entrypoint, {
  chat_id: 'abc.xyz',
  caption: 'My photo',
  photo: 'https://placehold.co/600x400.png'
});
```

##### cURL

```bash
curl -X POST "https://bot-api.zaloplatforms.com/bot<BOT_TOKEN>/sendPhoto" \
  -H "Content-Type: application/json" \
  -d '{
    "chat_id": "abc.xyz",
    "caption": "My photo",
    "photo": "https://placehold.co/600x400.png"
  }'
```

##### cURL (upload)

```bash
curl -X POST "https://bot-api.zaloplatforms.com/bot<BOT_TOKEN>/sendPhoto" \
  -F "chat_id=abc.xyz" \
  -F "caption=My photo" \
  -F "photo=@./photo.jpg"
```

### Parameters

| Trường | Kiểu dữ liệu | Bắt buộc | Mô tả |
|---|---|---|---|
| `chat_id` | String | true | ID của người nhận hoặc ID của nhóm |
| `photo` | String hoặc File | true | Đường dẫn HTTPS trực tiếp tới hình ảnh cần gửi, hoặc nội dung tệp hình ảnh khi gửi bằng `multipart/form-data` (tệp phải nằm trong trường tên `photo`) |
| `caption` | String | false | Nội dung văn bản của tin nhắn sẽ được gửi kèm, với độ dài từ 1 đến 2000 ký tự |

Chỉ truyền hình ảnh theo **một** cách: đường dẫn hoặc tệp tải lên. Nếu truyền cả hai hoặc không truyền cái nào, yêu cầu sẽ bị từ chối.

Lưu ý

Đường dẫn trong `photo` phải là đường dẫn HTTPS công khai (cổng mặc định), trỏ trực tiếp tới hình ảnh. Đường dẫn không hợp lệ sẽ bị từ chối.

Giới hạn

- Chỉ hỗ trợ hình ảnh định dạng **JPEG**, **PNG** và **WebP**.
- Kích thước tối đa là **10MB** khi tải tệp lên bằng `multipart/form-data` và **2MB** khi gửi qua đường dẫn.
- Mỗi lần gọi `sendPhoto` được tính vào hạn mức tin nhắn hàng tháng của Bot.

Khi hình ảnh không hợp lệ, phản hồi trả về mã `424`. Chi tiết nằm trong trường `description`.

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

[Trước](/docs/apis/sendMessage.md) | [Kế tiếp](/docs/apis/sendSticker.md)
