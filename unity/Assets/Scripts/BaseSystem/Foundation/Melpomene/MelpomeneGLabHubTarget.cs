using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using Cysharp.Threading.Tasks;
using Foundation.GLabHub;
using UnityEngine;
using UnityEngine.Networking;

namespace Foundation.Melpomene
{
    /// <summary>
    /// Sends reports through GLab-UnityHub (<c>POST /v1/glab-unity/melpomene/reports</c>) with redacted
    /// log attachments. The Hub creates the GitHub Issue and uploads the logs to the bug-report Discord
    /// channel, so no GitHub token ships with the game. Authenticated with the user's own GLab-UnityHub
    /// token, resolved from per-user sources (<see cref="GLabHubCredentials"/>), never from the config asset.
    /// </summary>
    public class MelpomeneGLabHubTarget : IMelpomeneSubmitTarget
    {
        readonly MelpomeneRuntimeConfig _config;

        public MelpomeneGLabHubTarget(MelpomeneRuntimeConfig config)
        {
            _config = config;
        }

        public string DisplayName => "GLab-UnityHub";

        public async UniTask<MelpomeneSubmitResult> SubmitAsync(MelpomeneReportTicket ticket)
        {
            if (_config == null || !_config.IsValid)
            {
                return MelpomeneSubmitResult.Fail("Melpomene config is missing or invalid (glabHubUrl / repositoryOwner / repositoryName).");
            }

            if (!GLabHubEndpoints.TryNormalizeWebSocketUrl(_config.glabHubUrl, out var hubUrl))
            {
                return MelpomeneSubmitResult.Fail($"glabHubUrl is not a valid URL: {_config.glabHubUrl}");
            }

            var token = GLabHubCredentials.ResolveToken();
            if (string.IsNullOrEmpty(token))
            {
                return MelpomeneSubmitResult.Fail("GLab-UnityHub のトークンが未設定です。設定場所: " + GLabHubCredentials.DescribeSources());
            }

            string json;
            try
            {
                var logs = MelpomeneLogAttachmentCollector.Collect(ticket.includeRuntimeLog, ticket.includeLogFileTail);
                json = MelpomeneGLabHubReportBuilder.Build(
                    ticket,
                    MelpomeneLabelBuilder.Build(_config, ticket),
                    $"{_config.repositoryOwner}/{_config.repositoryName}",
                    logs);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Melpomene] Failed to build GLab-UnityHub report: {e.Message}");
                return MelpomeneSubmitResult.Fail(e.Message);
            }

            var url = GLabHubEndpoints.MelpomeneReportsUrl(hubUrl).AbsoluteUri;
            using (var request = new UnityWebRequest(url, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(Gzip(json));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Content-Encoding", "gzip");
                request.SetRequestHeader("Accept", "application/json");
                request.SetRequestHeader("Authorization", "Bearer " + token);
                request.SetRequestHeader("User-Agent", "Melpomene-Unity-Runtime");

                try
                {
                    await request.SendWebRequest();
                }
                catch (UnityWebRequestException e)
                {
                    var err = DescribeHttpFailure(e.ResponseCode, e.Text, e.Error);
                    Debug.LogError($"[Melpomene] GLab-UnityHub rejected the report: {err}");
                    return MelpomeneSubmitResult.Fail(err);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[Melpomene] Exception sending report to GLab-UnityHub: {e.Message}");
                    return MelpomeneSubmitResult.Fail(e.Message);
                }

                if (request.result != UnityWebRequest.Result.Success)
                {
                    var err = DescribeHttpFailure(request.responseCode, request.downloadHandler.text, request.error);
                    Debug.LogError($"[Melpomene] GLab-UnityHub rejected the report: {err}");
                    return MelpomeneSubmitResult.Fail(err);
                }

                return ParseSuccess(request.downloadHandler.text);
            }
        }

        static MelpomeneSubmitResult ParseSuccess(string text)
        {
            try
            {
                var response = GLabHubJsonReader.ParseObject(text);
                var issueUrl = GLabHubJsonAccess.Str(response, "issueUrl");
                if (string.IsNullOrEmpty(issueUrl)) return MelpomeneSubmitResult.Fail("GLab-UnityHub response has no issueUrl.");

                var result = MelpomeneSubmitResult.Ok(ParseIssueNumber(issueUrl), issueUrl);
                result.LogUrls = GLabHubJsonAccess.StrList(response, "logUrls", "url").ToArray();
                Debug.Log($"[Melpomene] Report sent via GLab-UnityHub: {issueUrl} (logs: {result.LogUrls.Length})");
                return result;
            }
            catch (FormatException e)
            {
                return MelpomeneSubmitResult.Fail($"GLab-UnityHub returned invalid JSON: {e.Message}");
            }
        }

        /// <summary>Issue number from ".../issues/123"; 0 when the URL has another shape.</summary>
        public static int ParseIssueNumber(string issueUrl)
        {
            if (string.IsNullOrEmpty(issueUrl)) return 0;
            var trimmed = issueUrl.TrimEnd('/');
            var slash = trimmed.LastIndexOf('/');
            return slash >= 0 && int.TryParse(trimmed.Substring(slash + 1), out var n) ? n : 0;
        }

        static string DescribeHttpFailure(long status, string body, string transportError)
        {
            switch (status)
            {
                case 401: return GLabHubErrorCodes.Describe(GLabHubErrorCode.Unauthorized);
                case 403: return GLabHubErrorCodes.Describe(GLabHubErrorCode.Forbidden);
                case 413: return "報告が大きすぎます (5 MiB 上限)。";
                case 429: return GLabHubErrorCodes.Describe(GLabHubErrorCode.RateLimited);
            }

            // Prefer the Hub's {code, message} error shape when present.
            try
            {
                var o = GLabHubJsonReader.ParseObject(body ?? string.Empty);
                var error = GLabHubJsonAccess.Obj(o, "error") ?? o;
                var message = GLabHubJsonAccess.Str(error, "message");
                if (!string.IsNullOrEmpty(message)) return $"HTTP {status}: {message}";
            }
            catch (FormatException)
            {
                // Not JSON (proxy error page etc.): fall through to the raw description.
            }
            return $"HTTP {status}: {transportError}";
        }

        static byte[] Gzip(string json)
        {
            var raw = Encoding.UTF8.GetBytes(json);
            using (var output = new MemoryStream())
            {
                using (var gzip = new GZipStream(output, System.IO.Compression.CompressionLevel.Optimal, leaveOpen: true))
                {
                    gzip.Write(raw, 0, raw.Length);
                }
                return output.ToArray();
            }
        }
    }
}
