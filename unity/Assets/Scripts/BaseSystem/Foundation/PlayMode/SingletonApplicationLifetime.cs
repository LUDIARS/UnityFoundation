using UnityEngine;

namespace Foundation.PlayMode
{
    internal static class SingletonApplicationLifetime
    {
#if UNITY_EDITOR
        [field: PlayModeResetIgnore("共通初期化から Reset が呼ばれ、終了フラグと購読を戻す")]
#endif
        internal static bool IsQuitting { get; private set; }

#if !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
#endif
        internal static void Reset()
        {
            IsQuitting = false;
            Application.quitting -= MarkQuitting;
            Application.quitting += MarkQuitting;
        }

        private static void MarkQuitting() => IsQuitting = true;
    }
}
