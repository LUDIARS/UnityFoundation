namespace Foundation.Melpomene
{
    /// <summary>バグ報告の送信モード。</summary>
    public enum MelpomeneSubmitMode
    {
        /// <summary>GitHub Issues API へ直接 POST(PAT 同梱)。プレイテスト限定。</summary>
        GitHubDirect,

        /// <summary>任意のリレーサーバへ POST。トークンはサーバ側に置く。</summary>
        Relay,

        /// <summary>
        /// GLab-UnityHub へ POST(ログ添付付き)。GitHub トークンは Hub 側。認証は利用者本人の
        /// GLab-UnityHub トークン(EditorPrefs / 環境変数 / ユーザーフォルダ。アセットには置かない)。
        /// </summary>
        GLabHub,
    }
}
