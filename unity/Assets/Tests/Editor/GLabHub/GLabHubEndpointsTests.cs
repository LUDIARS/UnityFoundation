using System;
using Foundation.GLabHub;
using NUnit.Framework;

namespace Foundation.Tests.Editor.GLabHub
{
    public class GLabHubEndpointsTests
    {
        [TestCase("wss://hub.example.test", "wss://hub.example.test/v1/glab-unity/ws")]
        [TestCase("https://hub.example.test/", "wss://hub.example.test/v1/glab-unity/ws")]
        [TestCase("wss://hub.example.test/v1/glab-unity/ws", "wss://hub.example.test/v1/glab-unity/ws")]
        [TestCase("ws://127.0.0.1:9000", "ws://127.0.0.1:9000/v1/glab-unity/ws")]
        [TestCase("  wss://hub.example.test?x=1  ", "wss://hub.example.test/v1/glab-unity/ws")]
        public void TryNormalize_AcceptsBaseOrFullUrl(string input, string expected)
        {
            Assert.IsTrue(GLabHubEndpoints.TryNormalizeWebSocketUrl(input, out var url));
            Assert.AreEqual(expected, url.AbsoluteUri);
        }

        [TestCase("")]
        [TestCase("hub.example.test")]
        [TestCase("ftp://hub.example.test")]
        public void TryNormalize_RejectsNonUrls(string input)
        {
            Assert.IsFalse(GLabHubEndpoints.TryNormalizeWebSocketUrl(input, out _));
        }

        [Test]
        public void MelpomeneReportsUrl_UsesHttpsOnSameHost()
        {
            var ws = new Uri("wss://hub.example.test/v1/glab-unity/ws");
            Assert.AreEqual("https://hub.example.test/v1/glab-unity/melpomene/reports", GLabHubEndpoints.MelpomeneReportsUrl(ws).AbsoluteUri);
            Assert.AreEqual("https://hub.example.test/health", GLabHubEndpoints.HealthUrl(ws).AbsoluteUri);
        }

        [Test]
        public void MelpomeneReportsUrl_KeepsPlainHttpAndPortForLoopback()
        {
            var ws = new Uri("ws://127.0.0.1:9000/v1/glab-unity/ws");
            Assert.AreEqual("http://127.0.0.1:9000/v1/glab-unity/melpomene/reports", GLabHubEndpoints.MelpomeneReportsUrl(ws).AbsoluteUri);
        }
    }
}
