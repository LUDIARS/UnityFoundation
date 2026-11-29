using Foundation.GLabHub;
using NUnit.Framework;

namespace Foundation.Tests.Editor.GLabHub
{
    /// <summary>Error code conversion (wire strings and close codes).</summary>
    public class GLabHubErrorCodesTests
    {
        [TestCase("unauthorized", GLabHubErrorCode.Unauthorized)]
        [TestCase("forbidden", GLabHubErrorCode.Forbidden)]
        [TestCase("not_found", GLabHubErrorCode.NotFound)]
        [TestCase("invalid_request", GLabHubErrorCode.InvalidRequest)]
        [TestCase("rate_limited", GLabHubErrorCode.RateLimited)]
        [TestCase("upstream_unavailable", GLabHubErrorCode.UpstreamUnavailable)]
        [TestCase("internal", GLabHubErrorCode.Internal)]
        public void FromWire_MapsEveryContractCode(string wire, GLabHubErrorCode expected)
        {
            Assert.AreEqual(expected, GLabHubErrorCodes.FromWire(wire));
            Assert.AreEqual(wire, GLabHubErrorCodes.ToWire(expected));
        }

        [TestCase("something_new")]
        [TestCase(null)]
        [TestCase("")]
        public void FromWire_UnknownCodesBecomeUnknown(string wire)
        {
            Assert.AreEqual(GLabHubErrorCode.Unknown, GLabHubErrorCodes.FromWire(wire));
        }

        [Test]
        public void FromCloseCode_MapsAuthCloses()
        {
            Assert.AreEqual(GLabHubErrorCode.Unauthorized, GLabHubErrorCodes.FromCloseCode(4401));
            Assert.AreEqual(GLabHubErrorCode.Forbidden, GLabHubErrorCodes.FromCloseCode(4403));
        }

        [TestCase(1000)]
        [TestCase(1001)]
        [TestCase(1006)]
        [TestCase(1011)]
        public void FromCloseCode_OtherClosesAreRetryable(int code)
        {
            Assert.IsNull(GLabHubErrorCodes.FromCloseCode(code));
        }

        [Test]
        public void IsTerminal_OnlyForAuthFailures()
        {
            Assert.IsTrue(GLabHubErrorCodes.IsTerminal(GLabHubErrorCode.Unauthorized));
            Assert.IsTrue(GLabHubErrorCodes.IsTerminal(GLabHubErrorCode.Forbidden));
            Assert.IsFalse(GLabHubErrorCodes.IsTerminal(GLabHubErrorCode.RateLimited));
            Assert.IsFalse(GLabHubErrorCodes.IsTerminal(GLabHubErrorCode.Disconnected));
        }

        [Test]
        public void Describe_ForbiddenStatesOverseasBlock()
        {
            // Contract change 2026-11-26: geo policy defaults to block, 4403 must say so.
            StringAssert.Contains("日本国外からの接続は許可されていません", GLabHubErrorCodes.Describe(GLabHubErrorCode.Forbidden));
        }

        [Test]
        public void Exception_UsesDescriptionWhenMessageMissing()
        {
            var e = new GLabHubException(GLabHubErrorCode.Unauthorized, null);
            Assert.AreEqual(GLabHubErrorCodes.Describe(GLabHubErrorCode.Unauthorized), e.Message);
            Assert.AreEqual("unauthorized", e.WireCode);
        }
    }
}
