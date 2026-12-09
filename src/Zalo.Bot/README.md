# Zalo.Bot

Independent .NET 11 client library for the **Zalo Bot API** (docs: <https://bot.zapps.me/docs>;
offline copy in [docs/](https://github.com/TanNhatCMS/Zalo.Bot/tree/main/docs) — scraped 2026-12-09, all 23 pages incl. 12 API references).
Adapted from [Telegram.Bot](https://github.com/TelegramBots/Telegram.Bot) (MIT — see
`LICENSE-Telegram.Bot.txt`), pruned to the **12 methods** the Zalo Bot API exposes, and extended
with an official-error-code taxonomy, a retry/backoff pipeline and access-token hygiene.

**Zero external dependencies**: references no NuGet packages (`System.Text.Json`
is part of the shared framework).

> Upgrading from `v1.x` to `v2.0.0`? See the [v2.0.0 Upgrade Guide & AI Migration Prompt](https://github.com/TanNhatCMS/Zalo.Bot/blob/main/UPGRADING.md).

## Quick start

```csharp
var options = new ZaloBotClientOptions(accessToken);            // token required, base URL optional
options.TimeoutSeconds = 40;                                     // per-request timeout (default 30)
var client   = new ZaloBotClient(options, httpClientFactory);    // HttpClient from IHttpClientFactory
Message sent = await client.SendMessage("5128471675483426707", "Hello bot");
```

- `ZaloBotClientOptions.Token` — bot access token. It is used **only** to build the request URL
  (`{BaseUrl}/bot{Token}/{method}`); it never appears in headers, bodies, logs or exceptions.
- `ZaloBotClientOptions.DefaultBaseUrl` = `https://bot-api.zaloplatforms.com` (official server);
  `LocalBotServer` is `true` when `BaseUrl` points to a custom/local server.
- `ZaloBotClientOptions.BotId` (`long?`) — numeric prefix parsed from before `:` in `Token`
  (or `null` when absent), exposed on `IZaloBotClient.BotId`.
- `IZaloBotClient` / `ZaloBotClient` also expose `GlobalCancelToken` (linked into every request,
  configurable via constructor `CancellationToken cancellationToken = default` before
  `TimeProvider?`), `ExceptionsParser` (`IExceptionParser`, defaults to `DefaultExceptionParser`),
  and `TestApi(CancellationToken)` (calls `GetMe` and returns `false` on `ZaloErrorCode.Unauthorized`).
- Events `OnMakingApiRequest` / `OnApiResponseReceived` (`AsyncEventHandler<...>`) allow
  observation of every request/response (e.g. for logging or metrics).

## QR login (get a bot token without storing one)

`ZaloBotLoginClient` ports the QR login flow from openclaw-zaloclawbot
(`packages/plugin/src/auth/login-qr.ts`). It is **not** one of the 12 Bot API methods: it talks
to the Zalo session service at `https://bot.zaloplatforms.com/agent/*` and needs no bot token —
that is why it is a separate client, not a method on `ZaloBotClient`.

How it works:

![QR login flow: RequestLoginAsync returns LoginUrl and Zbsk, the frontend renders the QR from LoginUrl, the user scans it with the Zalo app, WaitForLoginAsync polls get-login-status every 1.5 s until the scan is confirmed, expired sessions are refreshed up to 3 times, then a ZaloBotClient is created from the returned bot token.](docs/qr-login-flow.svg)

1. `RequestLoginAsync()` — `GET {sessionService}/agent/request-login` returns a
   `ZaloLoginSession`: `LoginUrl` (the URL to render as a QR code) + `Zbsk` (the session key).
   The session — and its QR — expires after 5 minutes.
2. The **frontend renders the QR code from `LoginUrl`**; the SDK never renders QR codes and
   adds no QR dependency. The user scans it with the Zalo app.
3. `WaitForLoginAsync(session)` polls `GET {sessionService}/agent/get-login-status?zbsk=...`
   every 1.5 s until the scan is confirmed, the session expires, or the timeout elapses.
   A confirmed result carries `BotToken` (+ `BotId`/`OwnerId`/`OaId` when reported) — store it
   securely yourself and create a `ZaloBotClient` from it. The SDK never stores credentials.
   Optionally verify it with `GetMe()` (not built into login, so the flow stays simple).

```csharp
var login = new ZaloBotLoginClient(); // defaults: 1.5 s poll, 5 min session, 3 attempts

// 1. Ask for a session and show its URL as a QR code (frontend renders it).
ZaloLoginSession session = await login.RequestLoginAsync();
ShowQrCode(session.LoginUrl); // your UI: render the QR from this link

// 2. Wait for the user to scan it.
ZaloLoginResult result = await login.WaitForLoginAsync(session);
if (!result.IsConnected)
{
    Console.WriteLine($"Login did not complete: {result.Status} — {result.Message}");
    return; // session expired/timed out: request a fresh one (step 1) for a new QR
}

// 3. Use the token like any other bot token.
var bot = new ZaloBotClient(result.BotToken!);
User me = await bot.GetMe(); // optional verification
await bot.SendMessage("5128471675483426707", "Xin chào từ .NET!");
```

`LoginAsync(onSessionReady)` is the same flow as a convenience: it requests a session, invokes
your callback with it (render the QR there), waits, and — when a session expires or times out —
requests a **fresh** session (up to `MaxLoginAttempts`, default 3) and invokes the callback again
with the new URL, so the frontend always sees every new QR and can re-render it. It returns the
first connected result, or the last expired/timed-out one.

```csharp
ZaloLoginResult result = await login.LoginAsync(session =>
{
    ShowQrCode(session.LoginUrl); // called again for every fresh session
    return Task.CompletedTask;
});
```

**No callback for login.** `request-login` is a parameterless GET — it registers no callback or
`redirect_url` anywhere, and the login flow has no callback endpoint. The scan confirmation is
learned **only by polling** `get-login-status`: the login URL is a Zalo page, Zalo marks the
session on their server, and this side finds out by polling every 1.5 s. Do not confuse this
with **webhooks** (`setWebhook`): a webhook is a callback too, but for **message updates after
login** — Zalo pushes updates to your `webhookBaseUrl` — not for reporting that the login
finished. The port therefore keeps the polling design and adds no login-callback endpoint.

Configuration (`ZaloBotLoginOptions`): `SessionServiceUrl` (default
`https://bot.zaloplatforms.com`, overridable for a compatible server), `PollInterval` (default
1.5 s), `SessionTimeout` (default 5 min), `MaxLoginAttempts` (default 3, `LoginAsync` only),
`RequestTimeout` (per-request HTTP timeout, default 30 s). All methods take a
`CancellationToken`; cancelling the wait throws `OperationCanceledException`. Network errors
while polling are retried until the deadline; HTTP 498 (or `code`/`error_code` 498) means the
session expired. The `zbsk` session key and the bot token never appear in exception messages.

## API methods (all of them)

Extension methods live in `ZaloBotClientExtensions.ApiMethods.cs`; request objects in `Requests/`;
result types in `Types/`. HTTP verb per docs/call-api: **GET for read APIs, POST for writes** (the
platform supports both verbs for every API — see "Call API conventions" below).

| API method       | Verb | Extension                                                      | Returns               |
| ---------------- | ---- | -------------------------------------------------------------- | --------------------- |
| `getMe`          | GET  | `GetMe()`                                                      | `User`                |
| `getUpdates`     | POST | `GetUpdates(offset, timeoutSeconds, limit)`                    | `Update[]`            |
| `sendMessage`    | POST | `SendMessage(chatId, text, parseMode?, textStyles?, ct)`       | `Message`             |
| `sendPhoto`      | POST | `SendPhoto(chatId, photo, caption?)` (`InputFile`)             | `Message`             |
| `sendSticker`    | POST | `SendSticker(chatId, sticker)`                                 | `Message`             |
| `sendVoice`      | POST | `SendVoice(chatId, voice)` (`InputFile`)                       | `Message`             |
| `sendFile`       | POST | `SendFile(chatId, file, fileName?, caption?)` (`InputFile`)    | `Message`             |
| `sendChatAction` | POST | `SendChatAction(chatId, action)` (`ChatAction` enum)           | `bool`                |
| `setWebhook`     | POST | `SetWebhook(url, secretToken?)`                                | `SetWebhookResult`    |
| `testWebhook`    | POST | `TestWebhook()`                                                | `WebhookVerification` |
| `deleteWebhook`  | POST | `DeleteWebhook()`                                              | `bool`                |
| `getWebhookInfo` | GET  | `GetWebhookInfo()`                                             | `WebhookInfo?`        |

`Message` (result of `send*` calls) carries what the platform guarantees — `MessageId` (**string**)
and `Date` (epoch **milliseconds**) — plus optional `sendFile` fields (`MessageType`, `FileName`,
`FileSize`, `Caption`) and audit helpers `RawJson` (platform result JSON) and `RequestJson` (the JSON
body the SDK sent, or `null` for parameterless / `multipart/form-data` requests), both token-free.
Extra/unknown fields from the platform are ignored, never throw.

`TestWebhook()` returns `Task<WebhookVerification>` (`Ok`, `Url`, `Outcome`, `Hint`) covering
all 7 documented `WebhookOutcome` values (`webhook.ok`, `webhook.http.403`, `webhook.http.404`,
`webhook.http.5xx`, `webhook.http.other`, `webhook.err.tls`, `webhook.err.unreachable`). Exceeding
the daily `testWebhook` rate limit returns `"ok": false` with `error_code: 426`.

### Sending files & media (URL, file id, and `multipart/form-data`)

`SendPhoto`, `SendVoice`, and `SendFile` accept an `InputFile` (`abstract class InputFile` with
subtypes `InputFileUrl`, `InputFileStream`, and `InputFileId`), backed by `FileRequestBase<TResponse>`.
Use factory helpers (`InputFile.FromUri`, `InputFile.FromStream`, `InputFile.FromBytes`,
`InputFile.FromFile`, `InputFile.FromFileId`, `InputFile.FromString`) or implicit conversions from
`string`, `Uri`, or `Stream`. `InputFileStream` uploads via `multipart/form-data` and is retry-safe:
seekable streams are rewound via a non-disposing wrapper, while non-seekable streams and file paths
are buffered once across retries.

```csharp
using Zalo.Bot.Types;

// sendFile via public HTTPS URL (max 20 MB; implicit string -> InputFileUrl)
Message urlFile = await client.SendFile(
    chatId: "5128471675483426707",
    file: "https://example.com/bao-cao.pdf",
    fileName: "bao-cao.pdf",
    caption: "Báo cáo tháng 8");

// sendFile via multipart/form-data upload (max 50 MB)
Message localFile = await client.SendFile(
    chatId: "5128471675483426707",
    file: InputFile.FromFile("./bao-cao.pdf"),
    caption: "Báo cáo tháng 8");

// sendPhoto & sendVoice via multipart/form-data
await client.SendPhoto("5128471675483426707", InputFile.FromBytes(pngBytes, "chart.png", "image/png"), caption: "Chart");
await client.SendVoice("5128471675483426707", InputFile.FromStream(aacStream, "audio.aac", "audio/aac"));
```

Platform limits & chat support:
- **`sendPhoto`**: supports 1-1 and group chats; JPEG, PNG, and WebP only; max **2 MB** via `photo` URL
  or **10 MB** via `multipart/form-data` upload (`photo` field); optional `caption` (1–2000 chars);
  invalid images return error `424`.
- **`sendVoice`**: supports **both 1-1 and group chats** (no longer 1-1 only); `.aac` audio only,
  max **16 MB**, no caption; sent via `voice_url` (HTTPS) or `multipart/form-data` (`voice` field);
  invalid audio returns error `428`.
- **`sendFile`**: supports 1-1 and group chats; max **20 MB** via `file_url` or **50 MB** via
  `multipart/form-data` (`file` field); optional `file_name` (<= 255 chars) and `caption` (<= 2000 chars);
  supports documents, archives, images, and audio/video; errors: `431` (`file_url` invalid),
  `432` (unsupported format), `433` (size exceeded).

## Call API conventions (docs bot.zapps.me/docs/call-api)

- **URL format**: `https://bot-api.zaloplatforms.com/bot{token}/{methodName}` — token sits directly
  after `/bot` (no separator). HTTPS only. `ZaloBotClientOptions` enforces this shape.
- **Method names are case-sensitive** — `sendMessage` ≠ `sendmessage`. The 12 names above are
  pinned by `Serialization/MethodNameTests.cs` (each verified against `bot.zapps.me/docs/apis/<name>/`).
- **HTTP verbs**: the platform accepts GET **and** POST for every API, and recommends GET when
  retrieving data. SDK mapping: pure parameterless reads (`getMe`, `getWebhookInfo`) use **GET**
  (base class `ParameterlessGetRequest<TResult>`); everything else — including `getUpdates`
  (long-poll, its docs page specifies POST) — uses **POST**. The sender honors `IRequest.HttpMethod`.
- **Parameter passing**: the platform accepts query string, form-urlencoded, JSON and
  `multipart/form-data` (file uploads only for `sendPhoto`, `sendVoice`, and `sendFile`). The SDK
  sends **`application/json; charset=utf-8`** (UTF-8 is mandatory) for JSON calls and
  **`multipart/form-data`** when an `InputFileStream` is supplied to `SendPhoto`, `SendVoice`, or
  `SendFile`.
- **Response envelope**: `{ok, result, error_code, description}` — parsing rules in "Wire contract"
  below.
- **getUpdates vs webhook are mutually exclusive** (docs/apis/getUpdates): if a webhook is
  registered, getUpdates returns nothing until `deleteWebhook` is called. Docs recommend webhooks
  for production, polling for local testing.

## Wire contract

- URL: `{BaseUrl}/bot{Token}/{methodName}` — GET for read APIs (`getMe`, `getWebhookInfo`), POST
  for the rest (see "Call API conventions"); `Content-Type: application/json; charset=utf-8`, or
  `multipart/form-data` for `InputFileStream` uploads on `sendPhoto`, `sendVoice`, and `sendFile`.
- Serialization: `JsonBotAPI.Options` — `SnakeCaseLower` naming policy, `WhenWritingDefault`
  ignore condition (null/0/false fields are omitted), `AllowReadingFromString` for numbers, and
  `JsonBotSerializerContext.Default` source-generation fallback for AOT/trimming on `net11.0`.
  Enum types (`ChatAction`, `FileType`) serialize via `EnumConverter<TEnum>` (`SnakeCaseLower`);
  `InputFile` URLs/IDs serialize via `InputFileConverter`; `IRequest.IsWebhookResponse` is ignored
  in JSON payloads.
- `ChatId` always serializes as a **string** (`ChatIdConverter`) — required by the platform even
  for numeric ids. Accepts numeric ids, `@handles` and any raw Zalo chat id.
- Response wrapper: `{"ok":bool,"result":...,"error_code":int,"description":string}`.
  Parsing rules (`ZaloSdkHttpSender.ParseWrapper`):
  - `ok:true` → success. `result` may be absent → `bool` calls get `true`, `SetWebhookResult`
    calls get an empty result, `WebhookVerification` (`testWebhook`) gets `{Ok = true}`, others get
    `null`/empty. `DeleteWebhook()` also treats `result: {"url":"", "updated_at":...}` as `true`.
  - `ok:false` (or `error_code`/`description` present) → failure → taxonomy below.
  - Non-object body or object with none of `ok`/`error_code`/`description` → `InvalidJsonException`
    with a **token-sanitized** body excerpt.
- Defensive mapping (`Internal/ZaloSdkPayloadMapper`): unknown shapes never throw — unrecognized
  updates map to `ContentType.Unknown`, malformed results to empty models. `getUpdates` results
  and webhook bodies both parse via `ParseUpdate`.

## Update payload (docs 7/12/2026)

- **getUpdates**: `result` is **one event object** `{event_name, message}` (same shape as the webhook
  body). `GetUpdates` returns it as a 1-element `Update[]`; an array `result` (older/Telegram-style
  payloads) is still accepted; `{}`/`null` → empty array. The documented parameter is only `timeout`;
  the SDK also sends `offset`/`limit` for compatibility (the platform ignores unknown fields) and the
  docs define no `update_id`, so `Update.Id` is `0` unless the platform sends one.
- **Webhook body**: `{event_name, message}` at the top level (no `{ok, result}` wrapper any more —
  the wrapper is still unwrapped when present). Supported `event_name` values include
  `message.text.received`, `message.image.received`, `message.sticker.received`, `message.voice.received`,
  `message.file.received`, `message.link.received`, and `message.unsupported.received`.
- **Classification**: `message.message_type` wins (`CHAT_TEXT`/`CHAT_PHOTO`/`CHAT_STICKER`/`CHAT_VOICE`/
  `CHAT_FILE`/`CHAT_LINK` → `ContentType.Text`/`Photo`/`Sticker`/`Voice`/`File`/`Link`); without it
  the type is inferred from fields/`event_name` before falling back to `Text`. Photos read `photo_url`
  (falls back to legacy `photo`); stickers prefer `sticker_url` (with legacy `url` fallback) over the
  sticker code; voice reads `voice_url`; files read `FileUrl`/`FileName`/`FileSize`; links read
  `LinkUrl`/`Title`/`Description`/`ThumbnailUrl`. Captions on photo or link messages map to `Text`
  while keeping `ContentType` as `Photo` or `Link`.
- **Extra fields on `Update`**: `MessageType`, `ChatType` (`PRIVATE`/`GROUP`), `FromIsBot`,
  `FileUrl`, `FileName`, `FileSize`, `LinkUrl`, `Title`, `Description`, `ThumbnailUrl`.

## sendMessage rich text

Per docs <https://bot.zapps.me/docs/apis/sendMessage>:

| Parameter    | Type                  | Required | Notes                                                                                          |
| ------------ | --------------------- | -------- | ---------------------------------------------------------------------------------------------- |
| `chat_id`    | String                | yes      | Recipient / conversation id                                                                    |
| `text`       | String                | yes      | 1–2000 chars; validated **locally** before any network call (`MaxMessageTextLength = 2000`)     |
| `parse_mode` | String                | no       | `"markdown"` or `"html"`                                                                        |
| `text_styles`| Array of style runs   | no       | Explicit styling; **ignored by the platform when `parse_mode` is also sent** (parse_mode wins)  |

`TextStyle` = `{ Start, Length, Styles }` → JSON `{"start":..,"len":..,"st":[..]}`. Offsets are
**UTF-16 code units** — the same unit as .NET `string` indexing, so `text.IndexOf(...)` /
`string.Length` values apply directly. Style codes are constants on `TextStyleCode`:

| Code                                   | Meaning                                    |
| -------------------------------------- | ------------------------------------------ |
| `b` `i` `u` `s`                        | bold / italic / underline / strikethrough  |
| `f_13` `f_15` `f_18` `f_20`            | font small / normal / large / very large   |
| `c_050a19` `c_15a85f` `c_f7b503` `c_f27806` `c_db342e` | default / green / yellow / orange / red |
| `lst_1` `lst_2`                        | unordered / ordered list                   |
| `ind_1` … `ind_5`                      | indentation levels 1–5                     |

Unknown codes are ignored by the platform; ranges outside the text are auto-adjusted or dropped.

```csharp
await client.SendMessage("5128471675483426707", "Xin chào bạn", textStyles:
[
    TextStyle.Of(0, 7, TextStyleCode.Bold, TextStyleCode.ColorRed),
]);
```

## Polling (adapted from Telegram.Bot's polling)

`namespace Zalo.Bot.Polling` + `ZaloBotClientExtensions.Polling.cs` — vòng lặp getUpdates
built into the SDK, mirroring the Telegram.Bot API surface:

- `ReceiverOptions { Offset (long?), Limit (1–100, default 100), TimeoutSeconds (default 25), DropPendingUpdates }`.
  **Zalo-specific deviations**: no `AllowedUpdates` (Zalo getUpdates has no such parameter);
  `Update.Id` is `long`; long-poll hold is set explicitly via `TimeoutSeconds` instead of reusing
  `client.Timeout` (the reference's approach races — client and server would cancel at the same
  moment). Rule: client `TimeoutSeconds` ≥ receiver `TimeoutSeconds` + 15. `TimeoutSeconds = 0`
  means short polling (tight loop — pace it yourself).
- `IUpdateHandler { HandleUpdateAsync, HandleErrorAsync }` + enum `HandleErrorSource`
  (`PollingError` — getUpdates failed, loop continues; `HandleUpdateError` — handler threw, loop
  continues; `FatalError` — loop stopped) + `DefaultUpdateHandler` delegate wrapper.
- Extensions on `IZaloBotClient`: `StartReceiving(...)` (fire-and-forget background loop, including
  generic `StartReceiving<TUpdateHandler>()` and delegate/IUpdateHandler overloads), `ReceiveAsync(...)`
  (blocking variant, including generic `ReceiveAsync<TUpdateHandler>()`), `DropPendingUpdates()`
  (short-poll + advance offset, returns the next offset). Loop behavior: dispatch each update,
  advance `offset = lastUpdateId + 1`, errors go to the error handler and the loop continues,
  `OperationCanceledException` stops it.
- Webhook vs polling are mutually exclusive on the platform (docs/apis/getUpdates) — delete the
  webhook before using the receiver.

**Event sugar on `ZaloBotClient`** (adapted from the reference's TelegramBotClient): subscribing
`client.OnUpdate += handler` automatically **starts** the polling loop; removing the last
`OnUpdate` subscriber automatically **stops** it. `client.OnError += handler` receives polling
errors/handler exceptions (without it, errors go to `Trace.WriteLine`). Zalo has no `UpdateType`,
so there is no `OnMessage` event — dispatch on `Update.ContentType`/`Update.Text` in your handler.

## Errors, retry and token hygiene

Taxonomy (`Zalo.Bot.Exceptions`: `Exceptions/ZaloSdkErrorTaxonomy.cs`, `Exceptions/ZaloErrorCode.cs`,
`Exceptions/ExceptionParser.cs`) maps all 17 documented codes (`400..503`). Errors can be customized
via `IZaloBotClient.ExceptionsParser` (`IExceptionParser`, defaulting to `DefaultExceptionParser`),
and `RequestException` exposes an optional `HttpStatusCode?` (`RequestException.HttpStatusCode`):

| Code | Constant (`ZaloErrorCode`) | Category     | Behavior                                      | Exception thrown            | Notes                                       |
| ---- | -------------------------- | ------------ | --------------------------------------------- | --------------------------- | ------------------------------------------- |
| 400  | `BadRequest`               | NonRetryable | fail fast                                     | `ApiRequestException`       | Missing or invalid parameter                |
| 401  | `Unauthorized`             | Token        | fail fast                                     | `ZaloBotTokenException`     | Expired or invalid token                    |
| 403  | `InternalServerError`      | ServerRetry  | retried **exactly once**                      | `ApiRequestException`       | Internal server error                       |
| 404  | `NotFound`                 | NonRetryable | fail fast                                     | `ApiRequestException`       | Invalid path or API name                    |
| 408  | `RequestTimeout`           | Retryable    | retried with backoff until `RetryMaxAttempts` | `ZaloBotRetryableException` | `getUpdates` long-poll timeout              |
| 410  | `InvalidChatId`            | NonRetryable | fail fast                                     | `ApiRequestException`       | Invalid `chat_id`                           |
| 422  | `CannotMessageUser`        | NonRetryable | fail fast                                     | `ApiRequestException`       | Bot not allowed to message `chat_id`        |
| 423  | `ProhibitedContent`        | NonRetryable | fail fast                                     | `ApiRequestException`       | Sensitive or prohibited content             |
| 424  | `InvalidPhoto`             | NonRetryable | fail fast                                     | `ApiRequestException`       | Invalid image (`sendPhoto`)                 |
| 425  | `InvalidSticker`           | NonRetryable | fail fast                                     | `ApiRequestException`       | Invalid sticker (`sendSticker`)             |
| 426  | `TestWebhookLimitExceeded` | NonRetryable | fail fast                                     | `ApiRequestException`       | Daily `testWebhook` limit exceeded          |
| 428  | `InvalidVoice`             | NonRetryable | fail fast                                     | `ApiRequestException`       | Invalid audio (`sendVoice`)                 |
| 429  | `QuotaExceeded`            | Retryable    | retried with backoff until `RetryMaxAttempts` | `ZaloBotRetryableException` | Monthly bot message quota exceeded          |
| 431  | `InvalidFileUrl`           | NonRetryable | fail fast                                     | `ApiRequestException`       | Invalid `file_url` (`sendFile`)             |
| 432  | `UnsupportedFileFormat`    | NonRetryable | fail fast                                     | `ApiRequestException`       | Unsupported file format (`sendFile`)        |
| 433  | `FileSizeExceeded`         | NonRetryable | fail fast                                     | `ApiRequestException`       | File exceeds size limit (`sendFile`)        |
| 503  | `ServiceUnavailable`       | Retryable    | retried with backoff until `RetryMaxAttempts` | `ZaloBotRetryableException` | System maintenance, retry later             |
| other| —                          | Unknown      | fail fast                                     | `ApiRequestException`       | Unmapped error code                         |

- Retry config on `ZaloBotClientOptions`: `RetryMaxAttempts` (default 3, total attempts),
  `RetryBaseBackoffSeconds` (default 2), `RetryBackoffMultiplier` (default 2.0 — delay before
  retry *i* is `base * mult^(i-1)`). After retries are exhausted the **last** attempt's
  code/description is thrown.
- Network / timeout failures throw `ZaloBotNetworkException` and are **not** retried inside the
  sender (callers decide).
- Every exception message (and the `InvalidJsonException` body excerpt) is sanitized through
  `TokenSanitizer` — the access token never leaks through message, `ToString()` or inner exceptions.
- Never log the request URL or raw bodies in caller code: the token lives in the URL only.

## Long-polling gotcha (getUpdates)

With long polling, the server holds the connection up to `timeoutSeconds`. If the SDK per-request
timeout is not strictly **longer** than the long-poll timeout, the client cancels the request just
as the server is about to answer → spurious timeouts. Configure an explicit
`timeoutSeconds` (e.g. 25 s) plus a buffer (e.g. 15 s) for the client's
per-request `TimeoutSeconds` (40 s). Hierarchy to preserve: **server long-poll < SDK per-request timeout**.

## Tests

`tests/Zalo.Bot.UnitTests` — **xUnit**, matching the `Telegram.Bot.Tests.Unit` layout
(`BaseUrlTests`, `BotIdTests`, `ChatIdTests`, `HttpContentTests`, `Polling/MockZaloBotClient`,
`Serialization/*`, `EnumConverter/*`, `Requests/*`, `Exceptions/*`), AAA pattern. HTTP is faked
with `FakeHttpMessageHandler` (enqueue JSON responses, inspect request URLs/bodies) via
`ZaloBotClientTestBase`, and polling is exercised with `MockZaloBotClient`. Run:

```bash
dotnet test Zalo.Bot.slnx -c Release
```

## Adding a new API method (recipe)

1. Request type in `Requests/` extending `RequestBase<TResponse>` (pure parameterless reads →
   `ParameterlessGetRequest<TResult>` = GET; file uploads → `FileRequestBase<TResponse>`; otherwise
   POST), with `"methodName"` = the documented API name copied **exactly** (camelCase, case-sensitive)
   and JSON properties via `[JsonPropertyName]` or the snake_case policy.
2. Extension method in `ZaloBotClientExtensions.ApiMethods.cs` (local validation of constraints
   such as text length goes here, before any network call).
3. New result type? Add a `Types/` model, register the request/model in `JsonBotSerializerContext`,
   and add a defensive parser in `Internal/ZaloSdkPayloadMapper` + a branch in
   `ZaloSdkHttpSender.MapResult`.
4. Tests in `tests/Zalo.Bot.UnitTests` with `FakeHttpMessageHandler` (assert URL, JSON body,
   mapping, error taxonomy paths).
5. Update the tables above and the docs links (<https://bot.zapps.me/docs/apis/{method}/>).
