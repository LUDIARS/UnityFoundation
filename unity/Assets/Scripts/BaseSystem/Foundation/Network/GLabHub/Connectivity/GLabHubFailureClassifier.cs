using System;

namespace Foundation.GLabHub
{
    /// <summary>
    /// Maps a failure during a connectivity check to an outcome and a user-facing reason
    /// (4401 / 4403 / unreachable / other). Pure — EditMode test target.
    /// </summary>
    public static class GLabHubFailureClassifier
    {
        /// <param name="duringConnect">True when the failure happened while opening the socket.</param>
        /// <param name="lastError">The connection's LastError (carries the close code reason), if any.</param>
        public static GLabHubCheckOutcome Classify(Exception error, bool duringConnect, GLabHubException lastError = null)
        {
            if (error is InvalidOperationException && !(error is ObjectDisposedException)) return GLabHubCheckOutcome.ConfigMissing;

            var hub = Unwrap(error) as GLabHubException;
            var code = hub?.Code;

            // A request failed only because the socket closed: the close code is the real reason.
            if (code == GLabHubErrorCode.Disconnected && lastError != null) code = lastError.Code;

            switch (code)
            {
                case GLabHubErrorCode.Unauthorized: return GLabHubCheckOutcome.Unauthorized;
                case GLabHubErrorCode.Forbidden: return GLabHubCheckOutcome.Forbidden;
            }

            if (duringConnect)
            {
                // Some proxies refuse the upgrade with a plain HTTP status instead of a close code.
                var message = Unwrap(error)?.Message ?? string.Empty;
                if (message.Contains("401")) return GLabHubCheckOutcome.Unauthorized;
                if (message.Contains("403")) return GLabHubCheckOutcome.Forbidden;
                return GLabHubCheckOutcome.ConnectFailed;
            }

            return GLabHubCheckOutcome.Failed;
        }

        /// <summary>Japanese reason shown in the setup tab and printed in batchmode.</summary>
        public static string Describe(GLabHubCheckOutcome outcome, Exception error)
        {
            var detail = Unwrap(error)?.Message;
            switch (outcome)
            {
                case GLabHubCheckOutcome.Ok:
                    return "成功";
                case GLabHubCheckOutcome.ConfigMissing:
                    return "設定が不足しています: " + detail;
                case GLabHubCheckOutcome.ConnectFailed:
                    return "Hub に接続できません (URL・ポート・Hub の起動状態・トンネルを確認してください): " + detail;
                case GLabHubCheckOutcome.Unauthorized:
                    return "4401: " + GLabHubErrorCodes.Describe(GLabHubErrorCode.Unauthorized);
                case GLabHubCheckOutcome.Forbidden:
                    return "4403: " + GLabHubErrorCodes.ForbiddenMessage;
                default:
                    return detail ?? "不明なエラー";
            }
        }

        static Exception Unwrap(Exception e)
        {
            while (e is AggregateException agg && agg.InnerException != null) e = agg.InnerException;
            return e;
        }
    }
}
