# Unity Editor から Praeforma を使う

関連タスク `actio:3e235527-8b1f-446b-baa4-5c0a7e717646`、`actio:bf074052-d383-4e92-bb23-366d3505356c`

UnityFoundation は Praeforma 本体と Praeforma Tela Adapter を、Unity の `.meta` ファイルを同梱する Git コミット `a4e9593d32aa641383e5735f2af5427b326c0cd2` に固定して導入する。Unity 6000.6.11f1 の Package Manager が `unity/Packages/manifest.json` の Git URL から両パッケージを解決する。社内リポジトリにアクセスできる Git 認証を用意する。

## 接続とプロジェクト選択

1. `Foundation > GLab Hub > 仕様` の「Praeforma を開く（断片登録）」を押す。`Window > LUDIARS > Praeforma` からも開ける。接続先は利用する Praeforma の Web UI または管理者から確認する。リモート接続には組織の HTTPS URL を使う。
2. Web UI でログインし、設定画面から自分の PASETO トークンをコピーする。Unity の **Login** で **Base URL** とトークンを入力し、**Save** または **Test Connection** を押す。トークンはパッケージがローカルの EditorPrefs に保存する。ソースや共有設定へ貼り付けない。トークンを消すときは **Clear** を使う。認証不要の開発用サーバーに限り、ループバック URL を指定して **Local loopback (no token)** を選べる。
3. **Projects** で **Reload** を押し、対象プロジェクトの **Activate** を選ぶ。**Specifications** で選択中のプロジェクトの仕様を確認できる。Praeforma の接続先・プロジェクトはウィンドウ上部に表示される。

## 断片を登録する

**Instructions** に指示やメモを書き、必要なら Hierarchy で対象を選んで **Use selected Unity object as target** を押す。**Save instruction to Pf** で送信し、`Saved to Pf:` の横に断片 ID が表示されたことを確認する。送信結果が不明な場合は **Retry the same saved request** を使う。登録した断片は Praeforma 側のデファードプランニングで構造化する。

## GameView でオーバーレイを表示する

1. Windows で Tela の CMake 配布物をインストールする。Praeforma の Git checkout は UnityFoundation の固定コミットと揃える。Praeforma ルートで以下を実行し、`<TelaConfig.cmake を含むディレクトリ>` を実際の絶対パスに置き換える。

   ```powershell
   cmake -S libraries/native-overlay/host -B build/praeforma-overlay -DTela_DIR="<TelaConfig.cmake を含むディレクトリ>" -DBUILD_TESTING=OFF
   cmake --build build/praeforma-overlay --config Release
   cmake --install build/praeforma-overlay --config Release --prefix build/praeforma-overlay/install
   ```

2. インストール先の `bin/praeforma_overlay.exe` と日本語対応の `.ttf` を、Editor から参照できる場所に配置する。GLab Hub の「GameView オーバーレイ設定」、または Praeforma の **Overlay** から設定ウィンドウを開き、両方の絶対パスを指定する。
3. GameView を開いてゲーム画面全体が見えるズームにし、「仕様オーバーレイを開始」を押す。Pf 側に同名シーンが一つあれば自動対応し、必要に応じてウィンドウの「Pf シーン」で指定できる。Tela の **Scenarios / specs** から仕様、検証状況、シーン基本要素、シナリオ追加パーツを切り替える。更新後は「仕様を再取得」、表示を終了するときは「停止」を押す。
4. Pf API から取得したオーバーレイ文書は一時ファイルでローカルホストに渡り、表示位置はローカルの名前付きパイプで伝わる。設定した Pf の接続先には対象プロジェクトの参照や断片本文と対象情報を送る。認証モードではトークンを Bearer ヘッダーに付ける。

## 復旧

- パッケージが見つからない場合は Package Manager と Console で Git 認証と解決状態を確認する。Tela の実行ファイルまたはフォントを移動した場合は、オーバーレイ設定で新しい絶対パスを入力して再開する。Tela ホストが未配置でも Praeforma 本体の各タブは使える。
- 導入を取り消すには `unity/Packages/manifest.json` から `jp.ludiars.praeforma` と `jp.ludiars.praeforma.tela` の二つの依存行を削除し、Package Manager にロックを再解決させる。トークンも消す場合は依存行を削除する前に **Login > Clear** を押す。
