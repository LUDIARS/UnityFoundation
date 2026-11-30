# Remote Debug プロトコル

制御チャネルは WebSocket、映像チャネルは WebRTC。両方とも同じ WS で完結する
(WebRTC のシグナリングも制御 WS に相乗りする)。

## 接続

- WS エンドポイント: `ws://<host>:<port>/ws`
- 接続直後に `hello` を送って役割を宣言する。
- `FOUNDATION_DEBUG_SHARED_KEY` を設定した場合、ブラウザはログインで取得した HttpOnly Cookie を使い、Unity は接続時に `Authorization: Bearer <共有キー>` を送る。
- 共有キーが空の場合は制御チャネルにログイン不要。仕様 API を利用できるのは `127.0.0.1` に待ち受け、ブラウザからも `localhost` または `127.0.0.1` で開いた場合に限る。

```jsonc
// クライアント -> サーバ
{ "v": 1, "type": "hello", "payload": { "role": "unity" | "panel", "name": "..." } }
// サーバ -> クライアント
{ "v": 1, "type": "welcome", "payload": { "sessionId": "...", "unityConnected": true } }
```

## エンベロープ

全メッセージ共通:

```jsonc
{
  "v": 1,            // プロトコルバージョン
  "type": "string",  // メッセージ種別
  "id": "string?",   // 任意。リクエスト/レスポンス対応付け
  "ts": 0,           // 送信側 unix ms
  "payload": {}      // 種別ごとの本体
}
```

## 制御メッセージ

| type | 方向 | payload | 説明 |
|------|------|---------|------|
| `command.list.request` | panel→unity | `{}` | コマンド一覧要求 |
| `command.list` | unity→panel | `{ commands: [{ name, description, kind }] }` | `kind`: `"action"` \| `"toggle"` |
| `command.invoke` | panel→unity | `{ name, value? }` | コマンド実行 (toggle は `value:boolean`) |
| `command.result` | unity→panel | `{ name, ok, message? }` | 実行結果 |
| `scene.load` | panel→unity | `{ scene }` | シーン遷移 |
| `blackboard.set` | panel→unity | `{ key, value }` | ブラックボード値書き込み |
| `master.reload` | panel→unity | `{ sheet }` | 指定シートを再取得させる (Data Studio 更新の反映) |
| `telemetry` | unity→panel | `{ fps, scene, sceneGuid?, memoryMB, time, gameTime?, clientName? }` | 定期送信 (既定 1s) |
| `unity.status` | server→panel | `{ connected }` | Unity の接続・交代・切断を通知 |
| `log` | unity→panel | `{ level, message }` | Unity ログ転送 (`level`: log/warning/error) |

制御メッセージは role に従って中継する。Unity 不在時、
panel→unity メッセージはサーバがバッファせず `error` (`unity_not_connected`) を返す。

`time` は Unix 時刻のミリ秒、`gameTime` は Unity の `Time.timeAsDouble` から取得したゲーム内の経過秒数。サーバーは `hello.name` を `clientName` としてパネルへ中継する。
開発ビルドでは、ビルド時にシーンのアセットパスと GUID の対応表を `RemoteDebugBehaviour` に保存する。
エディタ再生中はアセットパスから直接ひく。保存済みのシーンを特定できない場合は GUID を空にする。
既存のクライアントは追加フィールドを省略できる。

## 仕様パネル HTTP API

Actio 参照 `actio:14b19dce-bf38-4149-84e4-36e9a92143c6`。

| メソッド | パス | 内容 |
|---|---|---|
| POST | `/api/panel/login` | JSON の `{ key }` を検証し、ブラウザ用のセッション Cookie を発行 |
| GET | `/api/spec/status` | `{ configured }` を返す |
| GET | `/api/spec/scenes/:sceneGuid?offset=0` | シーンに紐づく仕様とプロジェクトの未体系化断片を取得。断片は 50 件ずつ |
| POST | `/api/spec/fragments` | JSON の `{ memo, sourceEventId, scene, sceneGuid, gameTime, clientName }` で断片を登録 |

共有キーが有効な場合は仕様 API も認証を要求する。未設定の非ローカル利用では仕様 API は 403 を返す。
Praeforma の URL とプロジェクト ID、PASETO トークンは Remote サーバーで管理する。
断片を再送する際は、最初の送信時に確定した UUID と本文をそのまま使う。

## WebRTC シグナリング (映像)

Unity が producer (映像送出)、panel が consumer。サーバが SFU として中継する。

| type | 方向 | payload |
|------|------|---------|
| `rtc.offer` | producer/consumer→server | `{ sdp }` |
| `rtc.answer` | server→producer/consumer | `{ sdp }` |
| `rtc.ice` | both | `{ candidate }` |

- Unity 接続時: Unity が `rtc.offer` を送る → サーバが受信用 PC を張り `rtc.answer`。
  Unity のトラックをサーバが保持する。
- panel が映像を要求: panel が `rtc.offer` → サーバが送信用 PC で Unity トラック
  (無ければ合成テスト映像) を載せて `rtc.answer`。

## エラー

```jsonc
{ "v": 1, "type": "error", "id": "<対応 id>", "payload": { "code": "string", "message": "string" } }
```

`code`: `unity_not_connected` | `bad_message` | `unknown_type` | `internal`。
