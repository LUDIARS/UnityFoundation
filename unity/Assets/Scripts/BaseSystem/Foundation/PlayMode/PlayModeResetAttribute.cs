using System;

namespace Foundation.PlayMode
{
    [AttributeUsage(AttributeTargets.Method, Inherited = false)]
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public sealed class PlayModeResetAttribute : Attribute
    {
        public PlayModeResetAttribute(params string[] fields)
        {
            Fields = fields;
        }

        internal string[] Fields { get; }
    }
}
