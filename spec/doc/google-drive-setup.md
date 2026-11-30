# Google Drive 連携の設定手順 (個人の Gmail で共有を受ける)

Musa の **Asset Importer** (`Tools/Musa/Asset Importer`) と **Asset Uploader** (`Tools/Musa/Asset Uploader`) が、
共有された Google Drive フォルダを読み書きできるようにする手順です。

- gcloud などのコマンド道具は**使いません**。ブラウザと Unity だけで設定します。
- フォルダの持ち主から**自分の Gmail アカウント宛てに共有**してもらう使い方を前提にしています。
- 所要時間の目安: 15〜20 分 (初回のみ)。

## 全体の流れ

1. Google Cloud で「自分専用の接続用アプリ」を作る (手順 1〜4)
2. そのアプリで自分の Gmail にログインし、長く使える鍵 (refresh token) を受け取る (手順 5)
3. フォルダを自分の Gmail に共有してもらう (手順 6)
4. 鍵を UnityFoundation の決まった場所に置き、Unity でフォルダ ID を入れる (手順 7〜8)

> 鍵 (client secret と refresh token) は**パスワードと同じ扱い**です。人に送らない・リポジトリにコミットしない・
> チャットに貼らないでください。置き場所の `musa/melpomene/google_token.json` は Git の記録対象から外してあります。

---

## 手順 1. Google Cloud のプロジェクトを作る

1. ブラウザで <https://console.cloud.google.com/> を開き、**共有を受ける Gmail アカウント**でログインします。
2. 画面上部のプロジェクト選択 → 「新しいプロジェクト」。名前は自由 (例: `my-unity-drive`) で作成します。
3. 作ったプロジェクトが選ばれていることを確認します。

## 手順 2. Google Drive API を有効にする

1. 左メニュー「API とサービス」→「ライブラリ」。
2. 「Google Drive API」を検索して開き、「有効にする」を押します。

詳しくは [Google Workspace API を有効にする](https://developers.google.com/workspace/guides/enable-apis#google-cloud-console) を参照してください。

## 手順 3. ログイン画面 (OAuth 同意画面) を用意する

> 公式の手順ページ (画面の見本はこちら): [Setting up OAuth 2.0 (Google ヘルプ)](https://support.google.com/googleapi/answer/6158849?hl=en) / [Setup (Google for Developers)](https://developers.google.com/identity/oauth2/web/guides/get-google-api-clientid)

1. 左メニューの **「Google Auth Platform」** を開きます。
   (古い画面では「API とサービス」→「OAuth 同意画面」という名前です)
2. **「ブランディング」**: アプリ名 (例: `My Unity Drive`)・サポート用メール (自分の Gmail) を入れて保存します。

   旧画面の「アプリ情報」の例です。画面は変わることがあります。

   ![旧 OAuth 同意画面のアプリ名とサポート用メールの入力欄](images/google-drive-setup/step-03-oauth-app-information.gif)

   出典: [Storebuilder Blueprint](https://developers.google.com/merchant/storebuilder/online/prerequisites) — Google, CC BY 4.0

3. **「対象」(Audience)**: ユーザーの種類は **「外部」** を選び、「テストユーザー」に**自分の Gmail** を追加します。

   「対象」の開き方とテストユーザーの追加は、[OAuth 同意画面を設定する](https://developers.google.com/workspace/guides/configure-oauth-consent) も参照できます。
4. 同じ「対象」の画面で、**公開ステータスを「本番環境」にします** (「アプリを公開」)。
   - 「テスト」のままだと、受け取った鍵が **7 日で使えなくなります**。
   - 自分だけで使う分には Google の審査は不要です。ログイン時に「Google はこのアプリを確認していません」と出ますが、
     自分で作ったアプリなので「詳細」→「(アプリ名) に移動」で進めて構いません。

## 手順 4. 接続用の ID と秘密の値 (OAuth クライアント) を作る

> 公式の手順ページ (画面の見本はこちら): [Setup (Google for Developers)](https://developers.google.com/identity/oauth2/web/guides/get-google-api-clientid)

1. 「Google Auth Platform」→ **「クライアント」** →「クライアントを作成」。
   (古い画面では「API とサービス」→「認証情報」→「認証情報を作成」→「OAuth クライアント ID」)
2. アプリケーションの種類は **「ウェブ アプリケーション」** を選びます。
3. 「承認済みのリダイレクト URI」に次を追加します (手順 5 で使います)。

   ```
   https://developers.google.com/oauthplayground
   ```

   旧画面の入力欄の例です。「承認済みのリダイレクト URI」には上記の Playground の URL を入れます。

   ![旧 OAuth クライアント作成画面のウェブ アプリケーションと承認済みのリダイレクト URI 欄](images/google-drive-setup/step-04-oauth-web-client.gif)

   出典: [Storebuilder Blueprint](https://developers.google.com/merchant/storebuilder/online/prerequisites) — Google, CC BY 4.0

4. 作成すると **クライアント ID** と **クライアント シークレット** が表示されます。手元に控えます。

## 手順 5. 長く使える鍵 (refresh token) を受け取る

Google 公式のブラウザ道具 **OAuth 2.0 Playground** を使います。

> 公式の手順ページ (画面の見本はこちら): [OAuth Playground の使い方 (Search Ads 360 API の例)](https://developers.google.com/search-ads/reporting/concepts/oauth-playground)

1. <https://developers.google.com/oauthplayground> を開きます。
2. 右上の歯車 (⚙) を押し、**「Use your own OAuth credentials」にチェック**を入れ、
   手順 4 のクライアント ID とクライアント シークレットを入れます。
   - これを入れないと、Playground の鍵は 24 時間で取り消されます。
   - 同じ設定画面で **「Access type」が「Offline」** になっていることを確かめます。
     Offline でないと、長く使える鍵 (refresh token) がもらえません。
3. 左の「Step 1」の入力欄に、使い方に合わせて次のどちらかを入れ、「Authorize APIs」を押します。

   | 使い方 | 入れる値 |
   |--------|----------|
   | 読むだけ (Asset Importer だけ使う) | `https://www.googleapis.com/auth/drive.readonly` |
   | 読み書き (Asset Uploader も使う) | `https://www.googleapis.com/auth/drive` |

   > `.../auth/drive.file` は選ばないでください。この値だと、人から共有されたフォルダの中身が見えません。

   画像は Search Ads 360 API の例です。Drive の設定では、下部の「Input your own scopes」に表の値を入れます。

   ![OAuth Playground の Step 1 にあるスコープ入力欄と Authorize APIs ボタン](images/google-drive-setup/step-05-oauth-playground-authorize.png)

   出典: [OAuth Playground](https://developers.google.com/search-ads/reporting/concepts/oauth-playground) — Google, CC BY 4.0

4. **共有を受ける Gmail** でログインし、許可します。
5. 「Step 2」で「Exchange authorization code for tokens」を押します。
6. 表示された **Refresh token** を控えます。
7. (任意) 鍵を受け取ったら、手順 4 の「承認済みのリダイレクト URI」から Playground の URL を消して構いません。
   受け取った鍵はそのまま使えます。

## 手順 6. フォルダを自分の Gmail に共有してもらう

フォルダの**持ち主**にお願いする作業です。

1. Google Drive でフォルダを右クリック →「共有」。
2. 自分の Gmail アドレスを追加し、権限を選びます。
   - Asset Importer だけ使う: **閲覧者**
   - Asset Uploader も使う: **編集者**
3. 共有されたフォルダをブラウザで開き、URL の `folders/` の後ろの文字列を控えます。これが **フォルダ ID** です。

   ```
   https://drive.google.com/drive/folders/<ここがフォルダ ID>
   ```

> **共有ドライブ (Shared drives) の中のフォルダには、今は対応していません。**
> 持ち主の「マイドライブ」にあるフォルダを共有してもらってください。

## 手順 7. 鍵を UnityFoundation に置く

1. UnityFoundation のリポジトリ直下 (`unity/` フォルダと同じ階層) の `musa/melpomene/` に、
   `google_token.json` という名前のファイルを作ります。
2. 中身は次のとおりです。`...` を手順 4・5 で控えた値に置き換えます。

   ```json
   {
     "client_id": "....apps.googleusercontent.com",
     "client_secret": "...",
     "refresh_token": "...",
     "access_token": ""
   }
   ```

3. Git の記録対象から外れていることを確かめます。リポジトリ直下で次を実行し、
   `.gitignore` の行が表示されれば大丈夫です。何も表示されなければ、そのファイルはコミットしないでください。

   ```
   git check-ignore -v musa/melpomene/google_token.json
   ```

> `musa/melpomene/settings.json` にも `googleClientId` / `googleClientSecret` の欄がありますが、
> このファイルは**リポジトリに記録されるファイル**です。秘密の値はそちらに書かず、`google_token.json` に書いてください。

## 手順 8. Unity でフォルダ ID を入れて確かめる

1. Unity で `Tools/Musa/Asset Importer` を開きます。
2. 上部の「Global Settings」で、
   - **Asset Folder ID**: 手順 6 のフォルダ ID
   - **Google Auth URL**: **空のまま** (チーム用の認証サーバを使う方式なので、個人設定では使いません)
3. 画面に「認証済み (token)」と出れば完了です。

## うまくいかないとき

| 症状 | 原因と対処 |
|------|------------|
| 認証済みにならない | `google_token.json` の場所 (リポジトリ直下の `musa/melpomene/`) と、3 つの値が入っているかを確認する |
| 1 週間ほどで急に使えなくなった | 手順 3 の公開ステータスが「テスト」のまま。「本番環境」にして手順 5 からやり直す |
| フォルダの中身が見えない | 手順 5 で `drive.file` を選んだ / 共有先が別の Gmail / フォルダが共有ドライブの中 |
| アップロードだけ失敗する | 共有の権限が「閲覧者」、または手順 5 で `drive.readonly` を選んだ |
| `invalid_client` と出る | クライアント ID とシークレットの組み合わせ違い。手順 4 の値を貼り直す |
| `invalid_grant` と出る | 鍵が取り消された・期限切れ。手順 5 からやり直す |

## 鍵が漏れたかもしれないとき

1. Google Cloud の「認証情報」で、該当するクライアントのシークレットをリセットします (または削除します)。
2. <https://myaccount.google.com/permissions> で、作ったアプリのアクセスを削除します。
3. 手順 4〜5 をやり直し、`google_token.json` を書き換えます。

## 公式の手順ページ

Google の画面は時期によって名前や配置が変わります。この手順書と画面が違うときは、次の公式ページで最新の画面を確認してください。

- [Setting up OAuth 2.0 - API Console Help](https://support.google.com/googleapi/answer/6158849?hl=en)
- [Setup | Web guides | Google for Developers](https://developers.google.com/identity/oauth2/web/guides/get-google-api-clientid)
- [OAuth Playground | Search Ads 360 Reporting API](https://developers.google.com/search-ads/reporting/concepts/oauth-playground)

## 画像の出典とライセンス

| 画像 | 元ページ | ライセンス | 取得日 | 改変 |
| --- | --- | --- | --- | --- |
| [手順 3 の OAuth 同意画面](images/google-drive-setup/step-03-oauth-app-information.gif) | [Storebuilder Blueprint](https://developers.google.com/merchant/storebuilder/online/prerequisites) | [Google, CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | 2026-11-30 | 改変なし |
| [手順 4 の OAuth クライアント作成画面](images/google-drive-setup/step-04-oauth-web-client.gif) | [Storebuilder Blueprint](https://developers.google.com/merchant/storebuilder/online/prerequisites) | [Google, CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | 2026-11-30 | 改変なし |
| [手順 5 の OAuth Playground の Step 1](images/google-drive-setup/step-05-oauth-playground-authorize.png) | [OAuth Playground](https://developers.google.com/search-ads/reporting/concepts/oauth-playground) | [Google, CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | 2026-11-30 | 改変なし |

## 補足 (開発者向け)

- 読み込み場所: `MusaLocalPaths.GoogleTokenPath` (= リポジトリ直下 `musa/melpomene/google_token.json`)。
  Asset Importer と Asset Uploader で共通です。Uploader は旧置き場 `unity/google_drive_token.json` も後方互換で読みます。
- Uploader は環境変数 `GOOGLE_CLIENT_ID` / `GOOGLE_CLIENT_SECRET` / `GOOGLE_REFRESH_TOKEN` があればそれを優先します。
- チーム向けの認証サーバ (Lambda) 方式は [Musa ツール群](../tools/Musa.md) の「3a」を参照してください。
