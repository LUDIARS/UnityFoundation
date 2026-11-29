# Melpomene 送信先の選択 (Submit Destination)

ランタイム Melpomene のバグ報告送信先を**選択式**にする。従来は GitHub Issues API
へ直接送信(PAT 同梱)していたが、配布ビルドにトークンを載せないため、**任意の
リレーサーバ**(AWS Lambda でも自前サーバでも何でも)へ送れるようにする。

## 送信モード

`MelpomeneRuntimeConfig.submitMode`:

| モード | 説明 | 必須設定 |
|--------|------|----------|
| `GitHubDirect` | GitHub Issues API へ直接 POST(PAT 同梱)。プレイテスト限定。 | repositoryOwner / repositoryName / accessToken |
| `Relay` | 任意のリレーサーバへ POST。トークンはサーバ側に置きクライアントへ載せない。 | relayUrl |
| `GLabHub` | GLab-UnityHub へ POST(ログ添付付き)。GitHub トークンは Hub 側。認証は利用者本人の GLab-UnityHub トークン。 | glabHubUrl / repositoryOwner / repositoryName(トークンはアセットに置かない) |

`Relay` は URL が任意なので **AWS に限定されない**。`relayUrl` を自前サーバや
`foundation-debug-server` の `/api/melpomene/report` に向ければよい。

## クライアント設計 (Unity)

- `IMelpomeneSubmitTarget` — `UniTask<MelpomeneSubmitResult> SubmitAsync(ticket)` + `DisplayName`。
- `MelpomeneGitHubTarget` — GitHub 直送(従来 `MelpomeneIssueClient` 相当)。
- `MelpomeneRelayTarget` — `relayUrl` へリレー要求 JSON を POST。`relayAuthHeader` が
  非空なら `Authorization` ヘッダに載せる。
- `MelpomeneGLabHubTarget` — GLab-UnityHub へログ添付付きで POST(下記「GLab-UnityHub 送信」)。
- `MelpomeneSubmitTargetFactory.Create(config)` — `submitMode` から実装を選ぶ(純ロジック→単体テスト対象)。

`MelpomeneRuntimeConfig.IsValid` はモード依存にする(GitHubDirect=owner/repo/token、Relay=relayUrl)。

## リレー契約 (クライアント ⟷ サーバ共有)

### リクエスト `POST {relayUrl}`

```jsonc
{
  "title": "[Melpomene] ...",
  "body": "...(markdown)...",
  "labels": ["melpomene", "in-game-report", "high", "bug"],
  "category": "Bug",
  "priority": "High",
  "userName": "...",
  "sceneName": "...",
  "platform": "...",
  "appVersion": "...",
  "screenInfo": "...",
  "timestamp": "...",
  "source": "melpomene-runtime",
  "clientVersion": "1.0.0-runtime"
}
```

`relayAuthHeader` 設定時は HTTP ヘッダ `Authorization: <relayAuthHeader>` を付与する。

### レスポンス(正規化)

```jsonc
{ "success": true, "issueNumber": 123, "issueUrl": "https://...", "error": null }
```

HTTP 2xx かつ `success:true` で成功。それ以外は失敗として `error` を表示する。

## リファレンス・リレー (foundation-debug-server)

`server/` に `POST /api/melpomene/report` を追加する。GitHub トークンは**サーバ側 env**
で保持し、クライアントには載せない。

| env | 説明 |
|-----|------|
| `MELPOMENE_GITHUB_TOKEN` | Issues 書込権限のトークン |
| `MELPOMENE_REPO` | `owner/repo` |
| `MELPOMENE_RELAY_AUTH` | 任意。設定時、`Authorization` ヘッダ一致を要求 |

未設定時は `503 { success:false, error:"relay_not_configured" }`。これは「AWS 以外の
サーバへ送る」具体例の 1 つで、`relayUrl` を別サーバに向ければ差し替え可能。

## GLab-UnityHub 送信 (`GLabHub` モード)

GLab-UnityHub 契約 v1 §4a。全体は [GLabHub.md](../Network/GLabHub.md)。

### ログの収集と伏せ字

- `MelpomeneLogCollector` が `Application.logMessageReceivedThreaded` を `MelpomeneLogBuffer`(既定 2000 行・上限 2 MiB)へ溜める。
  `MelpomeneRuntimeConfig.collectLogs` が true のとき、`SubsystemRegistration` で開始する(起動直後のログも残す)。
- 報告画面のトグル: 「実行中ログを添付」(既定 `attachRuntimeLogByDefault`)、「Editor.log / Player.log の末尾を添付」
  (既定 `attachLogFileTailByDefault`、`Application.consoleLogPath` の末尾 512 KiB)。
- `MelpomeneLogAttachmentCollector` が集めた直後に `MelpomeneLogRedactor` で伏せ字にする(伏せ字前の文字列を送る経路は無い):
  - `glu_…` → `glu_[REDACTED]`
  - メールアドレス → `[REDACTED_EMAIL]`
  - `C:\Users\<名前>\`(`/` 区切りも)→ `C:\Users\[USER]\`

### リクエスト `POST {Hub}/v1/glab-unity/melpomene/reports`

- ヘッダ: `Authorization: Bearer <GLab-UnityHub トークン>`、`Content-Type: application/json`、`Content-Encoding: gzip`。
- URL は `glabHubUrl`(WS URL またはホスト)から同じホストの http(s) に読み替える(`GLabHubEndpoints.MelpomeneReportsUrl`)。
- トークンは `GLabHubCredentials` が利用者ごとの場所から解決する: エディタの EditorPrefs(Foundation/GLab Hub)→ 環境変数
  `GLAB_UNITY_HUB_TOKEN` → `~/.glab-unity-hub/token`。見つからなければ送信せず失敗を表示する。

```jsonc
{
  "title": "[Melpomene] ...",
  "body": "...(markdown)...",
  "category": "Bug",
  "priority": "High",
  "labels": ["melpomene", "in-game-report", "high", "bug"],
  "repo": "<repositoryOwner>/<repositoryName>",   // Hub の glabUnityHub.melpomeneRepos にあるものだけ通る
  "logs": [ { "name": "runtime.log", "contentBase64": "..." }, { "name": "Editor.log", "contentBase64": "..." } ]
}
```

本文(gzip 前)が 5 MiB を超える場合は、大きいログから古い側を切り詰め、先頭に
`[... truncated by Melpomene to fit the 5 MiB report limit ...]` を付ける(`MelpomeneGLabHubReportBuilder`)。

### レスポンス

```jsonc
{ "issueUrl": "https://github.com/<owner>/<repo>/issues/123", "logUrls": ["https://cdn.discordapp.com/..."] }
```

HTTP 2xx かつ `issueUrl` ありで成功(Issue 番号は URL 末尾から読む)。401 / 403 / 413 / 429 はそれぞれ
トークン無効 / 国外・GLab 外 / 5 MiB 超過 / レート制限として表示する。WS の `melpomene.report` はログ無し・本文のみ。
