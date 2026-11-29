# Foundation Remote を自分の PC で動かす手順

動いている Unity のゲームを、ブラウザから操作・観察する **Foundation Remote** を、
チームの共用サーバではなく**自分の PC だけで**動かすための手順です。

```
[Unity (エディタ / 開発ビルド)] ──WebSocket──▶ [確認用サーバ (server/)] ◀── [ブラウザのパネル]
        RemoteDebugBehaviour                     Node.js、自分の PC で起動        http://<アドレス>:<番号>/
```

- 確認用サーバは `server/` フォルダにあります (詳しい仕様は [server/README.md](../../server/README.md)、
  [Remote Debug 仕様](../code/Remote/RemoteDebug.md))。
- リリースビルドには Foundation Remote は含まれません (エディタと Development Build だけで動きます)。

> **大事な注意**: 確認用サーバの操作用の通り道には**合言葉 (認証) がありません**。
> つながった人は、場面の切り替えや確認用コマンドの実行ができます。
> 必ず「自分の PC だけ」か「自分の Tailscale の中だけ」で使ってください。

---

## 手順 1. 必要なものを入れる

- **Node.js 20 以上** (<https://nodejs.org/>)
- 画面の中継も使う場合のみ: Unity の `com.unity.webrtc` パッケージ (このリポジトリには導入済み)

## 手順 2. 確認用サーバを起動する

1. ターミナル (PowerShell) で UnityFoundation の `server` フォルダへ移動し、初回だけ部品を入れます。

   ```powershell
   npm install
   ```

2. 待ち受けるアドレスと番号を決めて起動します。

   ```powershell
   $env:FOUNDATION_DEBUG_HOST = "127.0.0.1"
   $env:FOUNDATION_DEBUG_PORT = "8797"
   npm run dev
   ```

   - **アドレス (`FOUNDATION_DEBUG_HOST`)**: 自分の PC の中だけで使うなら `127.0.0.1`。
     指定しないと `0.0.0.0` (同じネットワークの全員から届く) になるので、必ず指定してください。
     スマホなど別の端末から使う場合は、手順 5 のとおり Tailscale のアドレスにします。
   - **番号 (`FOUNDATION_DEBUG_PORT`)**: 標準は `8787` です。ほかのアプリがその番号を使っている PC では
     起動に失敗するので、空いている番号 (例: `8797`) にしてください。
     LUDIARS の Concordia を動かしている PC では、`8787` はナレッジフロー機能が使うため**必ず変えてください**。

3. ブラウザで `http://127.0.0.1:8797/` を開き、パネルが表示されれば起動できています。

## 手順 3. Unity からつなぐ

1. 最初に読み込まれるシーン (ブートストラップシーン) の空の GameObject に **`RemoteDebugBehaviour`** を追加します。
2. インスペクタで次を入れます。

   | 項目 | 値 |
   |------|----|
   | Host | 手順 2 のアドレス (例: `127.0.0.1`) |
   | Port | 手順 2 の番号 (例: `8797`) |
   | Client Name | 自由 (パネルに表示される名前) |

3. 再生すると、ブラウザのパネルに Unity の接続が表示されます。FPS・メモリ・ログが届き、確認用コマンドを押せます。

## 手順 4. (任意) 追加の機能

### 画面の中継

1. `Edit > Project Settings > Player > Scripting Define Symbols` に `FOUNDATION_REMOTE_WEBRTC` を追加します。
2. `RemoteDebugBehaviour` の Capture Camera に中継したいカメラを指定します。

### Web で作ったゲームデータを読み込ませる

`GameSettings.MasterDataAPIURI` (`unity/Assets/Scripts/BaseSystem/GameSettings.cs`) を
`http://127.0.0.1:8797/master` に変えると、パネルの Data Studio で作ったデータを Unity が読みます。
これはコードの書き換えなので、**自分の PC の中だけで変え、コミットしないでください**。

### ゲーム内のバグ報告を自分の GitHub へ送る

サーバ起動前に次も設定すると、Melpomene のバグ報告を受け取って GitHub の Issue にします。
設定しなければこの機能は止まったまま (503) です。

```powershell
$env:MELPOMENE_GITHUB_TOKEN = "<自分の GitHub トークン (Issues の書き込み権限)>"
$env:MELPOMENE_REPO         = "<owner>/<repo>"
$env:MELPOMENE_RELAY_AUTH   = "<自分で決めた合言葉>"   # 任意。設定すると合言葉の一致する報告だけ受け付ける
```

GitHub トークンはパスワードと同じ扱いです。スクリプトやリポジトリに書き残さないでください。

## 手順 5. スマホや別の PC から使う (Tailscale)

家の外の端末や別の PC から使うときは、**ネットに公開せず Tailscale を使ってください**。

1. 自分の PC と、使いたい端末の両方に Tailscale (<https://tailscale.com/>) を入れ、同じアカウントでログインします。
2. PC の Tailscale のアドレス (`100.` で始まる番号) を確認します (タスクトレイの Tailscale アイコン、または `tailscale ip -4`)。
3. 手順 2 の `FOUNDATION_DEBUG_HOST` をそのアドレスにして起動し直します。
   こうすると、Tailscale の中の端末からだけ届きます。
4. Unity の Host とブラウザで開くアドレスも、同じ `100.x.x.x` にします。

### ほかの人に見てもらうとき

- **ゲームを遊んでもらうだけなら、Foundation Remote は共有しないでください。** ビルドしたゲームを渡してください。
  ゲームのサーバを友だちと共有したい場合は、Tailscale 公式の手順
  [Share a private game server with friends](https://tailscale.com/docs/use-cases/personal-or-at-home-use/share-private-game-server) が参考になります。
- 一緒に画面を見ながら確かめたい場合だけ、Tailscale の **「端末の共有 (Share)」** で自分の PC を 1 台だけ共有します。
  管理画面の「Machines」で PC を選び、共有 (Share) からメールまたはリンクで招待します
  (公式の手順ページ: [Share your machines with other users](https://tailscale.com/docs/features/sharing))。
  相手は自分のアカウント (Gmail など) で Tailscale に入り、招待を受けるだけです。相手には共有した PC しか見えません。
  使われなかった招待リンクは 30 日で無効になります。
- 共有するときは、Tailscale 管理画面のアクセス制御 (Access controls) で、相手が使える番号を Foundation Remote の番号だけに
  絞ってください。公式の例 ([Share your machines with other users](https://tailscale.com/docs/features/sharing)) に合わせた設定例です
  (番号は手順 2 で決めたもの。実際の書式は管理画面のエディタで確認してください):

  ```jsonc
  {
    "grants": [
      // 管理者 (自分) は全部使える
      { "src": ["autogroup:admin"],  "dst": ["*"], "ip": ["*"] },
      // 共有した相手は、共有した PC の Foundation Remote の番号だけ
      { "src": ["autogroup:shared"], "dst": ["*"], "ip": ["tcp:8797"] }
    ]
  }
  ```

  - `autogroup:shared` は「共有の招待を受けた人の端末」をまとめて指す名前です ([公式の説明](https://tailscale.com/docs/reference/targets-and-selectors))。
    共有した相手は、共有された PC にしか届かないので、`dst` は `*` で構いません。
  - **`autogroup:member` (自分の Tailscale のメンバー全員) に「全部使える」を許可しないでください。**
    共有した PC については、その許可が共有相手にも効き、PC のほかのサービスまで届いてしまいます。
    はじめから入っている「全員が全部使える」設定も、上の例に置き換えてください。

- Tailscale の **Funnel** (インターネットへの公開) は使わないでください。合言葉の無い操作口が誰からでも届くようになります。

## 使い終わったら

- ターミナルで `Ctrl + C` を押してサーバを止めます。
- 共有していた場合は、Tailscale の管理画面で共有を取り消します。

## うまくいかないとき

| 症状 | 原因と対処 |
|------|------------|
| `EADDRINUSE` と出て起動しない | その番号はほかのアプリが使用中。`FOUNDATION_DEBUG_PORT` を別の番号にする |
| パネルに Unity が出てこない | Unity の Host / Port がサーバと同じか確認する。ビルドの場合は Development Build か確認する |
| 別の端末から開けない | `FOUNDATION_DEBUG_HOST` が `127.0.0.1` のまま。Tailscale のアドレスにして起動し直す。Windows のファイアウォールの許可も確認する |
| 画面が映らない | `FOUNDATION_REMOTE_WEBRTC` の定義と Capture Camera を確認する |
| バグ報告が 503 になる | `MELPOMENE_GITHUB_TOKEN` と `MELPOMENE_REPO` が未設定 |
| バグ報告が 401 になる | `MELPOMENE_RELAY_AUTH` と、送る側の合言葉が一致していない |
