# GLab-UnityHub クライアント (Foundation/Network/GLabHub)

GLab チームの Unity 開発用バイパス。Unity から WebSocket で **GLab-UnityHub** (Concordia の拡張モジュール) に繋ぎ、
Discord・Breviarium・Notion タスクボード・スプリント (テルプシコラ)・カリオペ・Praeforma の仕様を Unity 上で扱う。

- 関連タスク: Actio `actio:ffe5e656-52af-41fd-bf48-cb4329d2f539`
- 契約の正本: `E:/Document/Ars/.claude/work-records/2026-11-26-glab-unity-hub-contract.md` (GLab-UnityHub 契約 v1、§3・§4 の Unity 側)
- サーバ (Hub) 側は Concordia リポで実装する。メッセージ形式・メソッド名・close code はこの文書と Hub で共通。
- 対象 Unity: 6000.6.11f1 (`unity/ProjectSettings/ProjectVersion.txt`)

仕様タブから Praeforma の断片登録と GameView オーバーレイ設定も開ける。Praeforma 側の認証や Tela の配置は [Praeforma のセットアップ手順](../Tools/PraeformaIntegration.md) を参照。

## セットアップ手順

### 1. トークンを発行する (Discord)

1. GLab の Discord サーバーで `/glab-unity-token issue [label]` を実行する (label は PC 名など。省略可)。
2. 返信は本人にだけ見える (ephemeral)。`glu_` で始まるトークンが **1 回だけ** 表示されるのでコピーする。
   - 有効期限は既定 30 日。1 人 3 本まで。`/glab-unity-token list` で一覧、`/glab-unity-token revoke <prefix>` で失効
     (失効すると接続中の Unity も切断される)。
   - 発行できるのは GLab サーバーのメンバー本人だけ。DM や他サーバーからは使えない。

### 2. Unity でウィンドウを開いて貼る

1. メニュー **Foundation > GLab Hub** を開き、「セットアップ」タブを選ぶ。
2. 接続先を選ぶ。
   - **この PC の Hub に接続する (既定)**: `ws://127.0.0.1:<port>/v1/glab-unity/ws`。ポートは Concordia の
     `excubitor.catalog.yaml` にある `concordia-glab-unity-hub` の値を入力する (ポートは catalog が正本で、コードには持たない)。
   - **公開 Hub**: チェックを外して公開 URL (`wss://<公開ホスト名>/v1/glab-unity/ws`。ホスト名だけでも可) を入力する。
3. 「トークン」に貼り付けて「保存」。
   - トークンは **EditorPrefs (この PC の OS ユーザー領域) にだけ** 保存する。Assets・ProjectSettings・リポジトリには書かない。
4. 認証方式は通常 `Header` (Authorization: Bearer)。ヘッダを送れない環境向けに `Frame` (接続直後の auth フレーム) も選べる。

### 3. 接続テスト

「接続テスト」を押すと次の順に実行し、段ごとの結果を画面に出す。

| 段 | 内容 | 失敗時の表示 |
|----|------|--------------|
| 接続 | WebSocket を開く | 接続不可 (URL・ポート・Hub の起動・トンネルを確認) |
| 認証 + hub.whoami | トークンで認証し、本人の表示名・Discord ID・トークンのラベル・期限を取得 | 4401: トークンが無効 (未発行・失効・期限切れ) / 4403: 日本国外からの接続は許可されていません (または GLab 未参加) |
| hub.capabilities | 使えるメソッド・Notion ボード・Breviarium プロジェクトを取得 | エラーコードとメッセージ |

すべて OK なら他のタブが使える。4401 / 4403 で切られたときは **自動再接続しない** (状態バーにも理由を出す)。

### batchmode での疎通確認

Unity を開かずに疎通だけ確かめる入口。URL とトークンは環境変数から読み、トークンはログにもファイルにも出さない。

```bat
set GLAB_UNITY_HUB_PORT=<catalog のポート>
rem 公開 Hub なら代わりに: set GLAB_UNITY_HUB_URL=wss://<host>/v1/glab-unity/ws
set GLAB_UNITY_HUB_TOKEN=<トークン>
rem 任意: set GLAB_UNITY_HUB_AUTH_MODE=frame
"D:\Unity\Hub\6000.6.11f1\Editor\Unity.exe" -batchmode -nographics -projectPath unity -logFile - ^
  -executeMethod Foundation.GLabHubEditor.GLabHubConnectivityCheck.Run
```

- `-quit` は付けない (非同期で終わってから自分で終了する)。全体で 60 秒を超えると打ち切る。
- 出力は `[GLabHubCheck] OK  接続: …` のように 1 段 1 行、最後に `RESULT <outcome> (exit N)`。
- 終了コード: `0` 成功 / `2` 設定不足 / `3` 接続不可 / `4` 4401 (トークン無効) / `5` 4403 (国外・GLab 外) / `6` その他。

### プレイヤー (ビルド後) でトークンを使う場合

ゲーム内 Melpomene の GLab-UnityHub 送信は、エディタでは上の EditorPrefs のトークンを使う。プレイヤーでは次の順に探す
(いずれも利用者ごとの場所。ビルドには含めない):

1. 環境変数 `GLAB_UNITY_HUB_TOKEN` (URL は `GLAB_UNITY_HUB_URL`)
2. ユーザーフォルダ `~/.glab-unity-hub/token` (URL は `~/.glab-unity-hub/url`)

見つからなければ送信は「トークン未設定」で失敗する (黙って別経路に切り替えない)。

## 構成

```
unity/Assets/Scripts/BaseSystem/Foundation/Network/GLabHub/   (BasySystem, namespace Foundation.GLabHub)
  GLabHubClient            入口。接続と型付き API を束ねる
  GLabHubConnection        認証・受信ループ・id 対応付け・自動再接続 (Task ベース)
  IGLabHubTransport / GLabHubClientWebSocketTransport   System.Net.WebSockets.ClientWebSocket
  GLabHubFrameCodec / GLabHubFrame / GLabHubProtocol    メッセージ形式 (契約 v1)
  GLabHubPendingRequests   要求 id ↔ 応答の対応付けとタイムアウト
  GLabHubReconnectPolicy   指数バックオフ (1s, 2s, 4s … 上限 30s、ゆらぎ 20%)
  GLabHubErrorCode / GLabHubErrorCodes / GLabHubException   エラーコード変換
  IGLabHubDispatcher ほか   受信をメインスレッドへ戻す
  GLabHubEventRouter       event 購読
  GLabHubJsonReader / Writer / Access   自由形式 JSON (JsonUtility では扱えないため)
  GLabHubEndpoints / GLabHubCredentials   URL 導出・利用者ごとのトークン解決
  GLabHubSpecFilter        選択中スクリプトに関連する仕様の絞り込み
  Api/     Hub / Discord / Breviarium / Notion / Melpomene / Sprint / Calliope / Spec
  Models/  応答モデル
  Connectivity/  接続テスト (段ごとの結果・失敗分類・終了コード)

unity/Assets/Scripts/BaseSystemEditor/Editor/GLabHub/          (BasySystemEditor, namespace Foundation.GLabHubEditor)
  GLabHubWindow            メニュー Foundation/GLab Hub
  Tabs/                    セットアップ / Discord / Breviarium / Notion / スプリント / カリオペ / 仕様
  GLabHubEditorPrefs       EditorPrefs (URL・ポート・トークン・認証方式・プロジェクト)
  GLabHubEditorSession     エディタ共有の接続 (アセンブリ再読込・終了時に閉じる)
  GLabHubConnectivityCheck batchmode 入口
```

### スレッドと寿命

- `GLabHubClient` は **メインスレッドで生成** する。生成時の `SynchronizationContext` を捕まえ、結果と event をそこへ戻す。
  無い場合は例外 (黙って通知が届かない状態にしない)。明示的に `GLabHubQueueDispatcher` を渡して毎フレーム `Pump()` してもよい。
- 受信ループはスレッドプール上で動き、応答は `TaskCompletionSource` (RunContinuationsAsynchronously) で返す。
- `Dispose()` でソケットを閉じ、待機中の要求は `Disconnected` で失敗させる。エディタではアセンブリ再読込前と終了時に閉じる。

## プロトコル (契約 v1 の要約)

- 要求 `{"v":1,"id":"<client uuid>","type":"<method>","payload":{...}}`
- 応答 `{"v":1,"id":"<同じ id>","type":"result","payload":{...}}` / `{"v":1,"id":"…","type":"error","payload":{"code":"…","message":"…"}}`
- 通知 `{"v":1,"type":"event","payload":{"event":"<name>","data":{...}}}`
- 認証: `Authorization: Bearer <token>`、またはヘッダを送れない環境は接続後 5 秒以内の最初のフレーム
  `{"v":1,"type":"auth","payload":{"token":"…"}}`。
- close code: `4401` = トークン無し・失効・期限切れ・未知、`4403` = GLab から抜けた / 許可国外 (既定 `block`、JP 以外)。
  **どちらも自動再接続しない**。それ以外の切断は指数バックオフで再接続し、Discord の購読を張り直す。
- 1 フレーム 64 KiB。クライアントは送信前に超過を `invalid_request` として弾く。
- エラーコード `unauthorized` `forbidden` `not_found` `invalid_request` `rate_limited` `upstream_unavailable` `internal` は
  `GLabHubErrorCode` に対応する。クライアント独自に `Timeout` (既定 15 秒) / `Disconnected` / `Unknown` を持つ。

| API | メソッド |
|-----|----------|
| `client.Hub` | `hub.whoami` / `hub.capabilities` |
| `client.Discord` | `discord.channels.list` / `discord.messages.list` (limit ≤ 50) / `discord.messages.post` (≤ 2000 文字) / `discord.reactions.add` / `discord.subscribe` / `discord.unsubscribe`、`MessageReceived` (`event: discord.message`) |
| `client.Breviarium` | `breviarium.snapshot` (Breviarium の結果をそのまま返す。読み取り専用) |
| `client.Notion` | `notion.board.query` / `notion.board.update` / `notion.board.create` |
| `client.Melpomene` | `melpomene.report` (WS、ログ無し) |
| `client.Sprint` | `sprint.current` / `sprint.tasks.update` |
| `client.Calliope` | `calliope.product` / `calliope.refresh`、`Updated` (`event: calliope.updated`) |
| `client.Spec` | `spec.list` / `spec.get` / `spec.review` |

```csharp
var client = new GLabHubClient(new GLabHubConnectionOptions { Url = url, Token = token });
await client.ConnectAsync();
var me = await client.Hub.WhoAmIAsync();
await client.Discord.SubscribeAsync(channelId);
client.Discord.MessageReceived += m => Debug.Log($"{m.AuthorName}: {m.Content}");
await client.Discord.PostAsync(channelId, "Unity から投稿");
```

## エディタウィンドウのタブ

| タブ | 内容 |
|------|------|
| セットアップ | 接続先 (loopback ポート / 公開 URL)・トークン・認証方式・接続テストと段ごとの結果・whoami |
| Discord | チャンネル一覧、メッセージ (購読で自動更新)、投稿、返信、リアクション |
| Breviarium | `breviarium.snapshot` を Breviarium のキーのまま木構造で表示 |
| Notion | ボード選択、一覧 (ページ送り)、状態変更、新規作成 |
| スプリント | テルプシコラ。スプリント目標・期間・経過と消化の比較バー・状態別のタスク一覧・状態変更 |
| カリオペ | 要約・フェーズ・UX 価値・ドメインの関係図・未解決の問い・素材の取得日時・再生成。常に「下書き」と表示 |
| 仕様 | Praeforma の下書き仕様の一覧・本文・関連 PR・採否。Project ウィンドウで選んだスクリプトに関連するものへ絞り込む |

### テルプシコラ (スプリント) への作り直し

Musa の「Terpsichore」タブ (Unity コマンドサーバ) は **Command Server** タブに改名し、
テルプシコラの名前はスプリント可視化 (このウィンドウのスプリントタブ) に移した。
コマンドサーバの設定 `musa/terpsichore/unity_command_server.json` は `musa/unity-command-server/unity_command_server.json`
へ移した。旧配置に残っていれば起動時に自動で移動し、移動できなければ旧配置をそのまま読む (削除しない)。

### 仕様タブの絞り込み

`spec.list` の項目にはファイルパスが無いため、選択中スクリプトのクラス名・ファイル名が題名に含まれるか、
読み込み済みの本文にパス・ファイル名・クラス名 (単語境界つき) が含まれるかで判定する (`GLabHubSpecFilter`)。

## Melpomene のログ添付 (§4a)

- `MelpomeneLogCollector` が `Application.logMessageReceivedThreaded` を `MelpomeneLogBuffer`
  (既定 2000 行・上限 2 MiB のリングバッファ) に溜める。起動直後から溜めるため `SubsystemRegistration` で開始する
  (`MelpomeneRuntimeConfig.collectLogs`)。
- 報告画面で「実行中ログを添付」「Editor.log / Player.log の末尾を添付」を選べる (`Application.consoleLogPath` の末尾 512 KiB)。
- 送信前に `MelpomeneLogRedactor` で伏せ字にする: `glu_` トークン → `glu_[REDACTED]`、メールアドレス → `[REDACTED_EMAIL]`、
  `C:\Users\<名前>\` → `C:\Users\[USER]\`。
- 送信先 `MelpomeneSubmitMode.GLabHub` (`MelpomeneGLabHubTarget`) は `POST /v1/glab-unity/melpomene/reports` に
  `{title, body, category, priority, labels[], repo, logs:[{name, contentBase64}]}` を gzip で送る (Bearer)。
  本文が 5 MiB を超える場合はログの古い側から切り詰める。応答 `{issueUrl, logUrls:[...]}`。
  詳細は [MelpomeneDestination.md](../Debug/MelpomeneDestination.md)。

## テスト (EditMode)

`unity/Assets/Tests/Editor/GLabHub/` と `unity/Assets/Tests/Editor/Melpomene*Tests.cs`。

- メッセージの直列化: `GLabHubFrameCodecTests` / `GLabHubJsonTests` / `GLabHubModelsTests`
- id 対応付け: `GLabHubPendingRequestsTests` / `GLabHubConnectionTests` (フェイクのトランスポートで順不同の応答)
- 再接続のバックオフ: `GLabHubReconnectPolicyTests` / `GLabHubConnectionTests.Drop_ReconnectsWithExponentialBackoff`
- エラーコード変換: `GLabHubErrorCodesTests` / `GLabHubConnectivityTests` (4401 / 4403 / 接続不可と終了コード)
- 認証 2 経路: `GLabHubConnectionTests.HeaderAuth_*` / `FrameAuth_*`
- Melpomene: `MelpomeneLogBufferTests` / `MelpomeneLogRedactorTests` / `MelpomeneGLabHubReportBuilderTests`
- テストのトークンは固定文字列にせず乱数で作る (`GLabHubTestTokens`)。
