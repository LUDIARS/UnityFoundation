using UnityEngine;

namespace Foundation.Melpomene
{
    /// <summary>
    /// ゲーム起動時にバグ報告レポーターを常駐させるブートストラップ。
    /// シーンへの手動配置不要で、ビルド後のプレイヤーでも自動的に有効になる。
    /// 可用性は設定とビルド種別でゲートする（既定は開発ビルド/エディタのみ）。
    /// </summary>
    public static class MelpomeneRuntimeBootstrap
    {
        [global::Foundation.PlayMode.PlayModeResetIgnore("起動時にログ収集の再登録と一緒に初期化する")]
        static GameObject _instance;

#if UNITY_EDITOR
        internal static void ResetPlayModeState()
        {
            _instance = null;
            MelpomeneRuntimeConfig.ResetPlayModeState();
            MelpomeneLogCollector.Uninstall();
        }
#endif

        /// <summary>
        /// ログ収集はシーン読込より前に開始し、起動直後のログも報告に添付できるようにする。
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void InstallLogCollector()
        {
#if UNITY_EDITOR
            // 前回のログ購読を解除してから、新しい再生の収集を始める。
            ResetPlayModeState();
#endif
            var config = MelpomeneRuntimeConfig.Load();
            if (config == null || !config.collectLogs || !IsEnabled(config)) return;
            MelpomeneLogCollector.Install();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (_instance != null) return;

            var config = MelpomeneRuntimeConfig.Load();
            if (config == null) return;

            if (!IsEnabled(config)) return;

            _instance = new GameObject("[MelpomeneReporter]");
            Object.DontDestroyOnLoad(_instance);
            var reporter = _instance.AddComponent<MelpomeneReporter>();
            reporter.Initialize(config);

            Debug.Log("[Melpomene] Runtime reporter started.");
        }

        /// <summary>リリースビルドでは既定で無効。開発ビルド・エディタ・明示フラグ時のみ有効化。</summary>
        static bool IsEnabled(MelpomeneRuntimeConfig config)
        {
            return Application.isEditor || Debug.isDebugBuild || config.enableInReleaseBuild;
        }
    }
}
