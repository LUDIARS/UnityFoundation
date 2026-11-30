using System;
using UnityEngine;

namespace Foundation.Melpomene
{
    /// <summary>
    /// Feeds <see cref="Application.logMessageReceivedThreaded"/> into a shared <see cref="MelpomeneLogBuffer"/>
    /// so a report can attach what happened before it was opened. Install once at startup.
    /// </summary>
    public static class MelpomeneLogCollector
    {
        static readonly object Gate = new object();
        [global::Foundation.PlayMode.PlayModeResetIgnore("ログ購読の解除と一緒に初期化する")]
        static MelpomeneLogBuffer _buffer;

        /// <summary>The shared buffer, or null when the collector is not installed.</summary>
        public static MelpomeneLogBuffer Buffer
        {
            get
            {
                lock (Gate) return _buffer;
            }
        }

        public static bool IsInstalled => Buffer != null;

        /// <summary>Idempotent. Subsequent calls keep the first buffer.</summary>
        public static void Install(int maxLines = MelpomeneLogBuffer.DefaultMaxLines, int maxBytes = MelpomeneLogBuffer.DefaultMaxBytes)
        {
            lock (Gate)
            {
                if (_buffer != null) return;
                _buffer = new MelpomeneLogBuffer(maxLines, maxBytes);
            }
            Application.logMessageReceivedThreaded += OnLog;
            Application.quitting += Uninstall;
        }

        public static void Uninstall()
        {
            Application.logMessageReceivedThreaded -= OnLog;
            Application.quitting -= Uninstall;
            lock (Gate) _buffer = null;
        }

        static void OnLog(string condition, string stackTrace, LogType type)
        {
            var buffer = Buffer;
            if (buffer == null) return;

            var line = $"{DateTime.UtcNow:O} [{type}] {condition}";
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
            {
                if (!string.IsNullOrEmpty(stackTrace)) line += "\n" + stackTrace.TrimEnd();
            }
            buffer.Append(line);
        }
    }
}
