using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Foundation.Melpomene
{
    /// <summary>
    /// Reads the tail of Unity's own log file: Editor.log in the Editor, Player.log in a player
    /// (<see cref="Application.consoleLogPath"/>). The file is open for writing by Unity, so it is
    /// read with FileShare.ReadWrite.
    /// </summary>
    public static class MelpomeneLogFileTail
    {
        public const int DefaultMaxBytes = 512 * 1024;

        /// <summary>"Editor.log" / "Player.log" as appropriate (attachment name).</summary>
        public static string FileName
        {
            get
            {
                var path = Application.consoleLogPath;
                return string.IsNullOrEmpty(path) ? (Application.isEditor ? "Editor.log" : "Player.log") : Path.GetFileName(path);
            }
        }

        /// <summary>Whether a log file exists on this platform (some platforms log to the system log only).</summary>
        public static bool IsAvailable
        {
            get
            {
                var path = Application.consoleLogPath;
                return !string.IsNullOrEmpty(path) && File.Exists(path);
            }
        }

        /// <summary>Last <paramref name="maxBytes"/> bytes as UTF-8 text, starting at a line boundary.</summary>
        public static string Read(int maxBytes = DefaultMaxBytes)
        {
            var path = Application.consoleLogPath;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                throw new FileNotFoundException("Unity log file is not available on this platform.", path);
            }

            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                var length = stream.Length;
                var start = Math.Max(0, length - maxBytes);
                stream.Seek(start, SeekOrigin.Begin);

                var buffer = new byte[length - start];
                var read = 0;
                while (read < buffer.Length)
                {
                    var n = stream.Read(buffer, read, buffer.Length - read);
                    if (n <= 0) break;
                    read += n;
                }

                var text = Encoding.UTF8.GetString(buffer, 0, read);
                if (start > 0)
                {
                    // Drop the partial first line (and a possibly split UTF-8 sequence with it).
                    var nl = text.IndexOf('\n');
                    if (nl >= 0) text = text.Substring(nl + 1);
                }
                return text;
            }
        }
    }
}
