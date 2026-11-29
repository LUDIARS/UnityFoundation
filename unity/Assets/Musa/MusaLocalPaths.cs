using System.IO;
using UnityEngine;

/// <summary>
/// Musa のローカル設定ファイルの置き場所を一か所で決める。
/// NOTE: Application.dataPath は unity/Assets。リポジトリ直下の musa/ を指すには ../.. が要る
///       (MusaGlobalSettings と同じ基準)。
/// </summary>
public static class MusaLocalPaths
{
    /// <summary>リポジトリのルート (unity/ の 1 つ上)</summary>
    public static string RepositoryRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

    /// <summary>Melpomene / Drive 共通の設定 (追跡対象。秘密は書かない)</summary>
    public static string MelpomeneSettingsPath => Path.Combine(RepositoryRoot, "musa", "melpomene", "settings.json");

    /// <summary>Google Drive の OAuth 認証情報 (client_id / client_secret / refresh_token)。gitignore 対象</summary>
    public static string GoogleTokenPath => Path.Combine(RepositoryRoot, "musa", "melpomene", "google_token.json");

    /// <summary>旧 Uploader のトークン置き場 (unity/google_drive_token.json)。読み取りの後方互換のみ</summary>
    public static string LegacyUploaderTokenPath => Path.Combine(Application.dataPath, "..", "google_drive_token.json");
}
