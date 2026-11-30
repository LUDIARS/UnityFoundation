using System;

namespace Foundation.PlayMode
{
    [AttributeUsage(AttributeTargets.Field, Inherited = false)]
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public sealed class PlayModeResetIgnoreAttribute : Attribute
    {
        public PlayModeResetIgnoreAttribute(string reason)
        {
            Reason = reason;
        }

        public string Reason { get; }
    }
}
