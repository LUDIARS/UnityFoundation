using System;
using System.Net.WebSockets;
using Foundation.GLabHub;
using NUnit.Framework;

namespace Foundation.Tests.Editor.GLabHub
{
    /// <summary>接続テスト: failure classification (4401 / 4403 / unreachable), report text and exit codes.</summary>
    public class GLabHubConnectivityTests
    {
        [Test]
        public void Classify_ConnectExceptionIsUnreachable()
        {
            var outcome = GLabHubFailureClassifier.Classify(new WebSocketException("Unable to connect to the remote server"), duringConnect: true);
            Assert.AreEqual(GLabHubCheckOutcome.ConnectFailed, outcome);
        }

        [Test]
        public void Classify_HttpStatusDuringUpgrade()
        {
            Assert.AreEqual(GLabHubCheckOutcome.Unauthorized,
                GLabHubFailureClassifier.Classify(new WebSocketException("The server returned status code '401'"), duringConnect: true));
            Assert.AreEqual(GLabHubCheckOutcome.Forbidden,
                GLabHubFailureClassifier.Classify(new WebSocketException("The server returned status code '403'"), duringConnect: true));
        }

        [Test]
        public void Classify_CloseCodesAfterConnect()
        {
            Assert.AreEqual(GLabHubCheckOutcome.Unauthorized,
                GLabHubFailureClassifier.Classify(new GLabHubException(GLabHubErrorCode.Unauthorized, null), duringConnect: false));
            Assert.AreEqual(GLabHubCheckOutcome.Forbidden,
                GLabHubFailureClassifier.Classify(new GLabHubException(GLabHubErrorCode.Forbidden, null), duringConnect: false));
        }

        [Test]
        public void Classify_DisconnectedUsesTheCloseReason()
        {
            // whoami failed because the socket closed; the connection recorded 4403 as LastError.
            var outcome = GLabHubFailureClassifier.Classify(
                new GLabHubException(GLabHubErrorCode.Disconnected, "not connected"),
                duringConnect: false,
                lastError: new GLabHubException(GLabHubErrorCode.Forbidden, null));
            Assert.AreEqual(GLabHubCheckOutcome.Forbidden, outcome);
        }

        [Test]
        public void Classify_OtherFailures()
        {
            Assert.AreEqual(GLabHubCheckOutcome.Failed,
                GLabHubFailureClassifier.Classify(new GLabHubException(GLabHubErrorCode.Timeout, null), duringConnect: false));
            Assert.AreEqual(GLabHubCheckOutcome.ConfigMissing,
                GLabHubFailureClassifier.Classify(new InvalidOperationException("GLabHub: token is not set."), duringConnect: true));
            Assert.AreEqual(GLabHubCheckOutcome.Failed,
                GLabHubFailureClassifier.Classify(new AggregateException(new GLabHubException(GLabHubErrorCode.Internal, "x")), duringConnect: false));
        }

        [Test]
        public void Describe_4403MentionsOverseasBlock()
        {
            StringAssert.Contains("日本国外からの接続は許可されていません", GLabHubFailureClassifier.Describe(GLabHubCheckOutcome.Forbidden, null));
            StringAssert.StartsWith("4401", GLabHubFailureClassifier.Describe(GLabHubCheckOutcome.Unauthorized, null));
        }

        [Test]
        public void Report_ExitCodesAreStable()
        {
            Assert.AreEqual(0, (int)GLabHubCheckOutcome.Ok);
            Assert.AreEqual(2, (int)GLabHubCheckOutcome.ConfigMissing);
            Assert.AreEqual(3, (int)GLabHubCheckOutcome.ConnectFailed);
            Assert.AreEqual(4, (int)GLabHubCheckOutcome.Unauthorized);
            Assert.AreEqual(5, (int)GLabHubCheckOutcome.Forbidden);
            Assert.AreEqual(6, (int)GLabHubCheckOutcome.Failed);
        }

        [Test]
        public void Report_FormatListsStepsAndResult()
        {
            var report = new GLabHubConnectivityReport();
            report.Pass(GLabHubConnectivityProbe.StepConnect, "ws://127.0.0.1:1/v1/glab-unity/ws");
            report.Fail(GLabHubConnectivityProbe.StepWhoAmI, GLabHubCheckOutcome.Unauthorized, "4401: bad token");

            var text = report.Format();
            StringAssert.Contains("OK   接続", text);
            StringAssert.Contains("FAIL 認証 + hub.whoami: 4401: bad token", text);
            StringAssert.EndsWith("RESULT Unauthorized (exit 4): 4401: bad token", text);
            Assert.AreEqual(4, report.ExitCode);
        }

        [Test]
        public void LoopbackUrl_UsesGivenPort()
        {
            Assert.AreEqual("ws://127.0.0.1:43210/v1/glab-unity/ws", GLabHubEndpoints.LoopbackWebSocketUrl(43210).AbsoluteUri);
            Assert.Throws<ArgumentOutOfRangeException>(() => GLabHubEndpoints.LoopbackWebSocketUrl(0));
        }
    }
}
