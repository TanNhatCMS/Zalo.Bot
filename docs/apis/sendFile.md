<!-- Source: https://bot.zapps.me/docs/apis/sendFile/ (scraped 2026-12-09; upstream "Cập nhật lần cuối" ở đầu trang) -->

Cập nhật lần cuối: 14/10/2026

API cho phép Bot của bạn gửi tệp tin (tài liệu) đến người dùng trong cuộc trò chuyện 1-1 hoặc vào nhóm.

Tệp có thể được gửi theo hai cách: truyền đường dẫn `file_url`, hoặc tải trực tiếp nội dung tệp lên bằng `multipart/form-data`.

- **URL**: `https://bot-api.zaloplatforms.com/bot${BOT_TOKEN}/sendFile`
- **Method**: POST
- **Response Type**: application/json

#### Sample code

##### Nodejs

```js
const axios = require('axios');

const entrypoint = `https://bot-api.zaloplatforms.com/bot${BOT_TOKEN}/sendFile`;
const response = await axios.post(entrypoint, {
  chat_id: 'abc.xyz',
  file_url: 'https://example.com/bao-cao.pdf',
  caption: 'Báo cáo tháng 8'
});
```

##### cURL

```bash
curl -X POST "https://bot-api.zaloplatforms.com/bot<BOT_TOKEN>/sendFile" \
  -H "Content-Type: application/json" \
  -d '{
    "chat_id": "abc.xyz",
    "file_url": "https://example.com/bao-cao.pdf",
    "caption": "Báo cáo tháng 8"
  }'
```

##### cURL (upload)

```bash
curl -X POST "https://bot-api.zaloplatforms.com/bot<BOT_TOKEN>/sendFile" \
  -F "chat_id=abc.xyz" \
  -F "caption=Báo cáo tháng 8" \
  -F "file=@./bao-cao.pdf"
```

### Parameters

| Trường | Kiểu dữ liệu | Bắt buộc | Mô tả |
|---|---|---|---|
| `chat_id` | String | true | ID của người nhận hoặc ID của nhóm |
| `file_url` | String | true* | Đường dẫn HTTPS trực tiếp tới tệp cần gửi. Bắt buộc nếu không tải tệp lên qua `multipart/form-data` |
| `file` | File | true* | Nội dung tệp, chỉ dùng khi gửi bằng `multipart/form-data` (tệp phải nằm trong trường tên `file`). Bắt buộc nếu không truyền `file_url` |
| `file_name` | String | false | Tên hiển thị của tệp trong cuộc trò chuyện. Nếu bỏ trống, hệ thống lấy tên từ `file_url` hoặc từ tệp tải lên. Tối đa 255 ký tự |
| `caption` | String | false | Chú thích đi kèm tệp. Tối đa 2000 ký tự |

\* Phải truyền **đúng một** trong hai: `file_url` hoặc `file`. Nếu truyền cả hai hoặc không truyền cái nào, yêu cầu sẽ bị từ chối.

Lưu ý

`file_url` phải là đường dẫn HTTPS công khai (cổng mặc định), trỏ trực tiếp tới tệp. Đường dẫn không hợp lệ sẽ bị từ chối.

Giới hạn

- Kích thước tối đa là **50MB** khi tải tệp lên bằng `multipart/form-data` và **20MB** khi gửi qua `file_url`.
- Chỉ hỗ trợ các định dạng: tài liệu (`.pdf`, `.doc`, `.docx`, `.xls`, `.xlsx`, `.ppt`, `.pptx`, `.odt`, `.ods`, `.odp`, `.rtf`, `.txt`, `.csv`), tệp nén (`.zip`, `.rar`, `.7z`, `.gz`), hình ảnh (`.png`, `.jpg`, `.jpeg`, `.gif`, `.webp`) và âm thanh/video (`.mp3`, `.m4a`, `.aac`, `.wav`, `.mp4`, `.mov`). Phần mở rộng của `file_name` (hoặc của tên tệp nếu bỏ trống `file_name`) phải là một trong các định dạng trên và đúng với tệp.
- Mỗi lần gọi `sendFile` được tính vào hạn mức tin nhắn hàng tháng của Bot.

Khi tệp không hợp lệ, phản hồi trả về mã `431` (`file_url` không hợp lệ), `432` (định dạng không được hỗ trợ) hoặc `433` (vượt quá kích thước). Chi tiết nằm trong trường `description`.

### Sample response

```json
{
  "ok": true,
  "result": {
    "message_id": "82599fa32f56d00e8941",
    "date": 1749632637199,
    "message_type": "CHAT_FILE",
    "file_name": "bao-cao.pdf",
    "file_size": 284193,
    "caption": "Báo cáo tháng 8"
  }
}
```

---

[Trước](/docs/apis/sendVoice.md) | [Kế tiếp](/docs/apis/sendChatAction.md)
