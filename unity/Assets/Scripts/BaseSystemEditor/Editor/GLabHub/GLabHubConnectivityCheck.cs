using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Foundation.GLabHub;
using UnityEditor;
using UnityEngine;

namespace Foundation.GLabHubEditor
{
    /// <summary>
    /// Batchmode connectivity check:
    /// <code>
    /// Unity.exe -batchmode -nographics -projectPath unity -logFile - \
    ///   -executeMethod Foundation.GLabHubEditor.GLabHubConnectivityCheck.Run
    /// </code>
    /// Do not pass <c>-quit</c>: the check is asynchronous and exits the Editor itself.
    /// Reads <c>GLAB_UNITY_HUB_TOKEN</c> and either <c>GLAB_UNITY_HUB_URL</c> or <c>GLAB_UNITY_HUB_PORT</c>
    /// (loopback); optional <c>GLAB_UNITY_HUB_AUTH_MODE=frame</c>. Prints one line per step and
    /// <c>RESULT …</c>; the exit code is <see cref="GLabHubCheckOutcome"/> (0 = success).
    /// The token is read from the environment only and is never printed or written anywhere.
    /// </summary>
    public static class GLabHubConnectivityCheck
    {
        const string LogPrefix = "[GLabHubCheck] ";
        const string PortEnvVar = "GLAB_UNITY_HUB_PORT";
        const string AuthModeEnvVar = "GLAB_UNITY_HUB_AUTH_MODE";
        static readonly TimeSpan OverallTimeout = TimeSpan.FromSeconds(60);

        public static void Run()
        {
            // Plain lines: stack traces on every Debug.Log would bury the result in the log.
            Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            RunAsync().Forget();
        }

        static async UniTaskVoid RunAsync()
        {
            var exitCode = (int)GLabHubCheckOutcome.Failed;
            try
            {
                exitCode = await CheckAsync();
            }
            catch (Exception e)
            {
                Print("RESULT Failed: " + e.Message);
            }
            finally
            {
                EditorApplication.Exit(exitCode);
            }
        }

        static async UniTask<int> CheckAsync()
        {
            if (!TryReadOptions(out var options, out var problem))
            {
                Print($"FAIL 設定: {problem}");
                Print($"RESULT {GLabHubCheckOutcome.ConfigMissing} (exit {(int)GLabHubCheckOutcome.ConfigMissing})");
                return (int)GLabHubCheckOutcome.ConfigMissing;
            }

            Print("URL: " + options.Url.AbsoluteUri + "  auth: " + options.AuthMode);
            using (var client = new GLabHubClient(options))
            using (var timeout = new CancellationTokenSource(OverallTimeout))
            {
                GLabHubConnectivityReport report;
                try
                {
                    report = await GLabHubConnectivityProbe.RunAsync(client, timeout.Token);
                }
                catch (OperationCanceledException)
                {
                    Print($"RESULT {GLabHubCheckOutcome.Failed} (exit {(int)GLabHubCheckOutcome.Failed}): {OverallTimeout.TotalSeconds:0} 秒以内に終わりませんでした");
                    return (int)GLabHubCheckOutcome.Failed;
                }

                foreach (var line in report.Format().Split('\n')) Print(line.TrimEnd('\r'));
                return report.ExitCode;
            }
        }

        static bool TryReadOptions(out GLabHubConnectionOptions options, out string problem)
        {
            options = null;
            problem = null;

            var token = Environment.GetEnvironmentVariable(GLabHubCredentials.TokenEnvVar);
            if (string.IsNullOrWhiteSpace(token))
            {
                problem = $"環境変数 {GLabHubCredentials.TokenEnvVar} が未設定です。";
                return false;
            }

            Uri url;
            var urlText = Environment.GetEnvironmentVariable(GLabHubCredentials.UrlEnvVar);
            var portText = Environment.GetEnvironmentVariable(PortEnvVar);
            if (!string.IsNullOrWhiteSpace(urlText))
            {
                if (!GLabHubEndpoints.TryNormalizeWebSocketUrl(urlText, out url))
                {
                    problem = $"{GLabHubCredentials.UrlEnvVar} が URL として不正です。";
                    return false;
                }
            }
            else if (int.TryParse(portText, out var port) && port >= 1 && port <= 65535)
            {
                url = GLabHubEndpoints.LoopbackWebSocketUrl(port);
            }
            else
            {
                problem = $"{GLabHubCredentials.UrlEnvVar} (公開 URL) か {PortEnvVar} (ローカル Hub のポート) を設定してください。";
                return false;
            }

            var mode = string.Equals(Environment.GetEnvironmentVariable(AuthModeEnvVar), "frame", StringComparison.OrdinalIgnoreCase)
                ? GLabHubAuthMode.Frame
                : GLabHubAuthMode.Header;

            options = new GLabHubConnectionOptions
            {
                Url = url,
                Token = token.Trim(),
                AuthMode = mode,
                // A one-shot check reports the first failure instead of retrying.
                AutoReconnect = false,
            };
            return true;
        }

        static void Print(string line)
        {
            // Debug.Log reaches stdout with "-logFile -"; Console covers hosts that capture it directly.
            Debug.Log(LogPrefix + line);
            Console.WriteLine(LogPrefix + line);
        }
    }
}
