using System.Collections.Generic;
using System.Text;

namespace Foundation.GLabHub
{
    /// <summary>Result of <see cref="GLabHubConnectivityProbe"/>: per-step results plus the overall outcome.</summary>
    public sealed class GLabHubConnectivityReport
    {
        public readonly List<GLabHubCheckStep> Steps = new List<GLabHubCheckStep>();
        public GLabHubCheckOutcome Outcome = GLabHubCheckOutcome.Ok;

        /// <summary>Failure reason when <see cref="Outcome"/> is not Ok.</summary>
        public string Reason;

        public GLabHubWhoAmI WhoAmI;
        public GLabHubCapabilities Capabilities;

        public bool IsOk => Outcome == GLabHubCheckOutcome.Ok;

        /// <summary>Process exit code for batchmode (0 = success).</summary>
        public int ExitCode => (int)Outcome;

        public void Pass(string step, string detail) => Steps.Add(new GLabHubCheckStep(step, true, detail));

        public void Fail(string step, GLabHubCheckOutcome outcome, string reason)
        {
            Steps.Add(new GLabHubCheckStep(step, false, reason));
            Outcome = outcome;
            Reason = reason;
        }

        /// <summary>Multi-line text for logs / stdout. Contains no token.</summary>
        public string Format()
        {
            var sb = new StringBuilder();
            foreach (var step in Steps) sb.AppendLine(step.ToString());
            sb.Append($"RESULT {Outcome} (exit {ExitCode})");
            if (!IsOk) sb.Append(": ").Append(Reason);
            return sb.ToString();
        }
    }
}
