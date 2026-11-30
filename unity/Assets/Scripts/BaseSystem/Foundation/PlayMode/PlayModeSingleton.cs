using System;

namespace Foundation.PlayMode
{
    /// <summary>シーンに置かない C# オブジェクトを型ごとに一つ保持する。</summary>
    public static class PlayModeSingleton<T> where T : class
    {
        private static readonly object Gate = new object();

#if UNITY_EDITOR
        [PlayModeResetIgnore("閉じた型ごとのインスタンスは SingletonResetRegistry が初期化する")]
#endif
        private static T _instance;

#if UNITY_EDITOR
        static PlayModeSingleton()
        {
            SingletonResetRegistry.Register(Reset);
        }

        private static void Reset()
        {
            lock (Gate)
                _instance = null;
        }
#endif

        public static T GetOrCreate(Func<T> factory)
        {
            if (factory == null)
                throw new ArgumentNullException(nameof(factory));

            lock (Gate)
                return _instance ??= factory() ?? throw new InvalidOperationException("シングルトンの生成処理が null を返しました。");
        }
    }
}
