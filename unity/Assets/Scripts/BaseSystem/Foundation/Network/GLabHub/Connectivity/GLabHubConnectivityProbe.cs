using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Foundation.GLabHub
{
    /// <summary>
    /// Runs the connection test in order — 接続 → 認証 + hub.whoami → hub.capabilities — and records
    /// each step with the failure reason (4401 / 4403 / unreachable). Shared by the setup tab and the
    /// batchmode entry point so both report the same thing.
    /// </summary>
    public static class GLabHubConnectivityProbe
    {
        public const string StepConnect = "接続";
        public const string StepWhoAmI = "認証 + hub.whoami";
        public const string StepCapabilities = "hub.capabilities";

        /// <summary>Runs every step on an already-constructed (not yet connected) client.</summary>
        public static async UniTask<GLabHubConnectivityReport> RunAsync(GLabHubClient client, CancellationToken ct = default)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            var report = new GLabHubConnectivityReport();

            try
            {
                await client.ConnectAsync(ct);
                report.Pass(StepConnect, client.Url.AbsoluteUri);
            }
            catch (Exception e)
            {
                Record(report, StepConnect, e, true, client.LastError);
                return report;
            }

            // The token is checked when the Hub answers the first request: a bad token closes with 4401
            // (header auth during upgrade, frame auth within 5 s), which fails this call.
            try
            {
                var me = await client.Hub.WhoAmIAsync(ct);
                report.WhoAmI = me;
                report.Pass(StepWhoAmI, $"{me.DisplayName} (Discord {me.DiscordUserId}, トークン「{me.TokenLabel}」, 期限 {me.ExpiresAt})");
            }
            catch (Exception e)
            {
                Record(report, StepWhoAmI, e, false, client.LastError);
                return report;
            }

            try
            {
                var caps = await client.Hub.CapabilitiesAsync(ct);
                report.Capabilities = caps;
                report.Pass(StepCapabilities,
                    $"メソッド {caps.Methods.Count} 件 / Notion ボード {caps.NotionBoards.Count} 件 / Breviarium プロジェクト {caps.BreviariumProjects.Count} 件");
            }
            catch (Exception e)
            {
                Record(report, StepCapabilities, e, false, client.LastError);
            }

            return report;
        }

        static void Record(GLabHubConnectivityReport report, string step, Exception e, bool duringConnect, GLabHubException lastError)
        {
            var outcome = GLabHubFailureClassifier.Classify(e, duringConnect, lastError);
            report.Fail(step, outcome, GLabHubFailureClassifier.Describe(outcome, e));
        }
    }
}
