using System;
using System.Collections.Generic;
using System.Text;
using Foundation.GLabHub;

namespace Foundation.Melpomene
{
    /// <summary>
    /// Builds the JSON body of <c>POST /v1/glab-unity/melpomene/reports</c>:
    /// <c>{title, body, category, priority, labels[], repo, logs:[{name, contentBase64}]}</c>,
    /// trimming the oldest part of the logs so the body stays within the Hub's 5 MiB limit. Pure.
    /// </summary>
    public static class MelpomeneGLabHubReportBuilder
    {
        public const string TruncatedMarker = "[... truncated by Melpomene to fit the 5 MiB report limit ...]\n";

        /// <summary>Headroom for JSON punctuation and attachment names.</summary>
        const int Overhead = 4 * 1024;

        public static string Build(
            MelpomeneReportTicket ticket,
            string[] labels,
            string repo,
            IList<MelpomeneLogAttachment> logs,
            int maxBytes = GLabHubProtocol.MaxReportBytes)
        {
            if (ticket == null) throw new ArgumentNullException(nameof(ticket));
            if (string.IsNullOrEmpty(repo)) throw new ArgumentException("repo is required", nameof(repo));

            var body = new Dictionary<string, object>
            {
                ["title"] = ticket.GenerateIssueTitle(),
                ["body"] = ticket.GenerateIssueBody(),
                ["category"] = ticket.category.ToString(),
                ["priority"] = ticket.priority.ToString(),
                ["labels"] = labels ?? Array.Empty<string>(),
                ["repo"] = repo,
            };

            var withoutLogs = Encoding.UTF8.GetByteCount(GLabHubJsonWriter.Write(body));
            var logBudget = maxBytes - withoutLogs - Overhead;
            if (logBudget < 0) throw new ArgumentException("report text alone exceeds the size limit");

            var fitted = FitToBudget(logs, logBudget);
            var encoded = new List<object>();
            foreach (var log in fitted)
            {
                encoded.Add(new Dictionary<string, object>
                {
                    ["name"] = log.Name,
                    ["contentBase64"] = Convert.ToBase64String(Encoding.UTF8.GetBytes(log.Content)),
                });
            }
            body["logs"] = encoded;

            return GLabHubJsonWriter.Write(body);
        }

        /// <summary>Base64 length of <paramref name="utf8Bytes"/> bytes.</summary>
        public static long Base64Length(long utf8Bytes) => (utf8Bytes + 2) / 3 * 4;

        /// <summary>
        /// Returns copies of <paramref name="logs"/> whose total base64 size fits <paramref name="budget"/>,
        /// cutting from the start of the largest logs first (the newest lines are the most relevant).
        /// </summary>
        public static List<MelpomeneLogAttachment> FitToBudget(IList<MelpomeneLogAttachment> logs, long budget)
        {
            var result = new List<MelpomeneLogAttachment>();
            if (logs == null) return result;
            foreach (var log in logs)
            {
                if (log != null) result.Add(new MelpomeneLogAttachment(log.Name, log.Content));
            }

            var markerBytes = Encoding.UTF8.GetByteCount(TruncatedMarker);
            while (true)
            {
                long total = 0;
                MelpomeneLogAttachment largest = null;
                long largestBytes = -1;
                foreach (var log in result)
                {
                    var bytes = Encoding.UTF8.GetByteCount(log.Content);
                    total += Base64Length(bytes);
                    if (bytes > largestBytes)
                    {
                        largest = log;
                        largestBytes = bytes;
                    }
                }

                if (total <= budget || largest == null || largestBytes <= markerBytes) return result;

                // Bytes to remove from this log so the total fits (base64 is 4/3 of raw), plus the marker.
                var excessRaw = (total - budget) * 3 / 4 + 4 + markerBytes;
                var keep = (int)Math.Max(0, largestBytes - excessRaw);
                largest.Content = TruncatedMarker + TailByBytes(largest.Content, keep);
            }
        }

        /// <summary>The last <paramref name="maxBytes"/> UTF-8 bytes of <paramref name="text"/>, on a char boundary.</summary>
        static string TailByBytes(string text, int maxBytes)
        {
            if (maxBytes <= 0) return string.Empty;
            var bytes = 0;
            var i = text.Length;
            while (i > 0)
            {
                var c = text[i - 1];
                int start, size;
                if (char.IsLowSurrogate(c) && i >= 2 && char.IsHighSurrogate(text[i - 2]))
                {
                    start = i - 2;
                    size = 4;
                }
                else
                {
                    start = i - 1;
                    // Lone surrogates are encoded as U+FFFD (3 bytes) by Encoding.UTF8.
                    size = c < 0x80 ? 1 : c < 0x800 ? 2 : 3;
                }
                if (bytes + size > maxBytes) break;
                bytes += size;
                i = start;
            }
            return text.Substring(i);
        }
    }
}
