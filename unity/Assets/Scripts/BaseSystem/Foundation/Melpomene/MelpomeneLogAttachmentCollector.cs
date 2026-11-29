using System.Collections.Generic;
using UnityEngine;

namespace Foundation.Melpomene
{
    /// <summary>
    /// Gathers the logs a report opted into — runtime ring buffer and/or Editor.log / Player.log tail —
    /// and redacts them. Redaction happens here so no caller can attach unredacted text.
    /// </summary>
    public static class MelpomeneLogAttachmentCollector
    {
        public const string RuntimeLogName = "runtime.log";

        public static List<MelpomeneLogAttachment> Collect(bool includeRuntimeLog, bool includeLogFileTail)
        {
            var result = new List<MelpomeneLogAttachment>();

            if (includeRuntimeLog)
            {
                var buffer = MelpomeneLogCollector.Buffer;
                if (buffer == null)
                {
                    Debug.LogWarning("[Melpomene] Runtime log was requested but the log collector is not installed (config.collectLogs = false?).");
                }
                else
                {
                    result.Add(new MelpomeneLogAttachment(RuntimeLogName, MelpomeneLogRedactor.Redact(buffer.Snapshot())));
                }
            }

            if (includeLogFileTail)
            {
                if (!MelpomeneLogFileTail.IsAvailable)
                {
                    Debug.LogWarning("[Melpomene] Log file tail was requested but no log file exists on this platform.");
                }
                else
                {
                    result.Add(new MelpomeneLogAttachment(MelpomeneLogFileTail.FileName, MelpomeneLogRedactor.Redact(MelpomeneLogFileTail.Read())));
                }
            }

            return result;
        }
    }
}
