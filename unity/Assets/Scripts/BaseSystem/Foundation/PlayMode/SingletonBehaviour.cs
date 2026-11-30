using UnityEngine;

namespace Foundation.PlayMode
{
    /// <summary>シーンに置くか、最初の利用時に作るコンポーネントを型ごとに一つ保持する。</summary>
    public abstract class SingletonBehaviour<T> : MonoBehaviour where T : SingletonBehaviour<T>
    {
#if UNITY_EDITOR
        [PlayModeResetIgnore("閉じた型ごとの参照は SingletonResetRegistry が初期化する")]
#endif
        private static T _instance;

#if UNITY_EDITOR
        static SingletonBehaviour()
        {
            SingletonResetRegistry.Register(() => _instance = null);
        }
#endif

        protected virtual bool PersistAcrossScenes => false;

        public static T Instance
        {
            get
            {
                if (SingletonApplicationLifetime.IsQuitting)
                    return null;
                if (_instance != null || !Application.isPlaying)
                    return _instance;

                var existing = FindAnyObjectByType<T>();
                if (existing != null)
                {
                    existing.ClaimInstance();
                    return _instance;
                }

                new GameObject(typeof(T).Name).AddComponent<T>();
                return _instance;
            }
        }

        protected void Awake() => ClaimInstance();

        // シーンを再読込しない再生では、既存コンポーネントにも再登録の機会が必要。
        protected void OnEnable() => ClaimInstance();

        private void ClaimInstance()
        {
            if (SingletonApplicationLifetime.IsQuitting || ReferenceEquals(_instance, this))
                return;

            if (!(this is T current) || _instance != null)
            {
                enabled = false;
                if (Application.isPlaying)
                    Destroy(this);
                else
                    DestroyImmediate(this);
                return;
            }

            _instance = current;
            if (Application.isPlaying && PersistAcrossScenes)
            {
                if (transform.parent == null)
                    DontDestroyOnLoad(gameObject);
                else
                    Debug.LogWarning($"[Foundation] {typeof(T).Name} をシーン間で保持するには、ルートの GameObject に配置してください。", this);
            }

            OnSingletonInitialize();
        }

        protected void OnDestroy()
        {
            if (!ReferenceEquals(_instance, this))
                return;

            _instance = null;
            OnSingletonDestroyed();
        }

        protected virtual void OnSingletonInitialize() { }

        protected virtual void OnSingletonDestroyed() { }
    }
}
