using Foundation.PlayMode;

namespace Foundation.Tests.Editor
{
    public sealed class PlayModeTestBehaviour : SingletonBehaviour<PlayModeTestBehaviour>
    {
        public int Value { get; set; }

        internal void InvokeAwake() => Awake();

        internal void InvokeOnEnable() => OnEnable();

        protected override void OnSingletonInitialize() => Value = 0;
    }
}
