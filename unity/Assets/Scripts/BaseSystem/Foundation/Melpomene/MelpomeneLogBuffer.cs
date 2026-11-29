using System;
using System.Collections.Generic;
using System.Text;

namespace Foundation.Melpomene
{
    /// <summary>
    /// Thread-safe ring buffer of log lines, bounded by line count (default 2000) and total UTF-16
    /// size (default 2 MiB). Oldest lines are dropped first. Pure — EditMode test target.
    /// </summary>
    public sealed class MelpomeneLogBuffer
    {
        public const int DefaultMaxLines = 2000;
        public const int DefaultMaxBytes = 2 * 1024 * 1024;

        readonly object _lock = new object();
        readonly Queue<string> _lines = new Queue<string>();
        long _bytes;

        public int MaxLines { get; }

        /// <summary>Budget in bytes, estimated as 2 bytes per char (string memory, not wire size).</summary>
        public int MaxBytes { get; }

        public MelpomeneLogBuffer(int maxLines = DefaultMaxLines, int maxBytes = DefaultMaxBytes)
        {
            if (maxLines < 1) throw new ArgumentOutOfRangeException(nameof(maxLines));
            if (maxBytes < 1) throw new ArgumentOutOfRangeException(nameof(maxBytes));
            MaxLines = maxLines;
            MaxBytes = maxBytes;
        }

        public int Count
        {
            get
            {
                lock (_lock) return _lines.Count;
            }
        }

        public long Bytes
        {
            get
            {
                lock (_lock) return _bytes;
            }
        }

        public void Append(string line)
        {
            if (line == null) return;

            // A single line larger than the whole budget is truncated rather than evicting everything.
            // (length + 1) * 2 <= MaxBytes, matching Size().
            var maxChars = Math.Max(0, MaxBytes / 2 - 1);
            if (line.Length > maxChars) line = line.Substring(0, maxChars);

            lock (_lock)
            {
                _lines.Enqueue(line);
                _bytes += Size(line);
                while (_lines.Count > MaxLines || _bytes > MaxBytes)
                {
                    _bytes -= Size(_lines.Dequeue());
                }
            }
        }

        public void Clear()
        {
            lock (_lock)
            {
                _lines.Clear();
                _bytes = 0;
            }
        }

        /// <summary>Current contents, oldest first, joined with '\n'.</summary>
        public string Snapshot()
        {
            lock (_lock)
            {
                var sb = new StringBuilder((int)Math.Min(_bytes / 2 + _lines.Count, int.MaxValue));
                foreach (var line in _lines) sb.Append(line).Append('\n');
                return sb.ToString();
            }
        }

        static long Size(string line) => (long)(line.Length + 1) * 2;
    }
}
