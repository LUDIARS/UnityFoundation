#if UNITY_EDITOR
using UnityEngine;

// ドメインを再読み込みしない Editor の再生でも、前回の状態を引き継がない。
internal static class FeaturePlayModeState
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    internal static void Reset()
    {
        Blackboard.ResetPlayModeState();
        CueOrchestrator.ResetPlayModeState();
        GameReporter.ResetPlayModeState();
        InjectSystem.ResetPlayModeState();
        PrefabStock.ResetPlayModeState();
        Quantizer.ResetPlayModeState();
        SceneTransition.ResetPlayModeState();
        SoundManager.ResetPlayModeState();
        WorldTimeComposer.ResetPlayModeState();
    }
}
#endif
