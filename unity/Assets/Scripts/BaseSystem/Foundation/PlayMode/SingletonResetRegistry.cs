#if UNITY_EDITOR
using System;
using System.Collections.Generic;

namespace Foundation.PlayMode
{
    // 型をまたいだ static の入れ物を、同じ再生開始処理から空にする。
    internal static class SingletonResetRegistry
    {
        private static readonly List<Action> Resets = new List<Action>();

        internal static void Register(Action reset)
        {
            lock (Resets)
                Resets.Add(reset);
        }

        internal static void ResetAll()
        {
            Action[] snapshot;
            lock (Resets)
                snapshot = Resets.ToArray();

            // 型の初期化やインスタンス取得と、登録一覧のロックを同時に持たない。
            foreach (var reset in snapshot)
                reset();
        }
    }
}
#endif
