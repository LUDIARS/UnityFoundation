#if UNITY_EDITOR
using DataManagement;
using Foundation.GLabHub;
using Network;
using UISystem;
using UnityEngine;

// ドメインを再読み込みしない Editor の再生でも、前回の状態を引き継がない。
internal static class FoundationPlayModeState
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    internal static void Reset()
    {
        MasterData.ResetPlayModeState();
        SequenceBridge.ResetPlayModeState();
        WebRequest.ResetPlayModeState();
        UIManager.ResetPlayModeState();
        GameEventRecorder.ResetPlayModeState();
        SceneLoader.ResetPlayModeState();
        GameSettings.ResetPlayModeState();
        GLabHubCredentials.ResetPlayModeState();
    }
}
#endif
