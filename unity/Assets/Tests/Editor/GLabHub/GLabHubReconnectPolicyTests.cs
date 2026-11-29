using System;
using Foundation.GLabHub;
using NUnit.Framework;

namespace Foundation.Tests.Editor.GLabHub
{
    /// <summary>Reconnect backoff: exponential, capped at 30 s.</summary>
    public class GLabHubReconnectPolicyTests
    {
        [Test]
        public void GetDelay_DoublesUntilThirtySecondCap()
        {
            var policy = new GLabHubReconnectPolicy(jitterRatio: 0);

            var expected = new[] { 1, 2, 4, 8, 16, 30, 30, 30 };
            for (var i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(TimeSpan.FromSeconds(expected[i]), policy.GetDelay(i + 1), $"attempt {i + 1}");
            }
        }

        [Test]
        public void GetDelay_DefaultCapIsThirtySeconds()
        {
            Assert.AreEqual(TimeSpan.FromSeconds(30), GLabHubReconnectPolicy.DefaultMaxDelay);
            Assert.AreEqual(TimeSpan.FromSeconds(30), new GLabHubReconnectPolicy(jitterRatio: 0).GetDelay(1000));
        }

        [Test]
        public void GetDelay_HugeAttemptDoesNotOverflow()
        {
            var policy = new GLabHubReconnectPolicy(jitterRatio: 0);
            Assert.AreEqual(TimeSpan.FromSeconds(30), policy.GetDelay(int.MaxValue));
        }

        [Test]
        public void GetDelay_NonPositiveAttemptIsTreatedAsFirst()
        {
            var policy = new GLabHubReconnectPolicy(jitterRatio: 0);
            Assert.AreEqual(TimeSpan.FromSeconds(1), policy.GetDelay(0));
        }

        [Test]
        public void GetDelay_JitterOnlyShortensWithinRatio()
        {
            var max = new GLabHubReconnectPolicy(jitterRatio: 0.2, random: () => 1.0);
            var none = new GLabHubReconnectPolicy(jitterRatio: 0.2, random: () => 0.0);

            // Compared in seconds with a tolerance: TimeSpan rounding of fractional ms differs between runtimes.
            Assert.AreEqual(3.2, max.GetDelay(3).TotalSeconds, 1e-3);
            Assert.AreEqual(4.0, none.GetDelay(3).TotalSeconds, 1e-3);
            Assert.AreEqual(24.0, max.GetDelay(10).TotalSeconds, 1e-3);
        }

        [Test]
        public void Constructor_RejectsInvalidSettings()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new GLabHubReconnectPolicy(initialDelay: TimeSpan.Zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GLabHubReconnectPolicy(initialDelay: TimeSpan.FromSeconds(5), maxDelay: TimeSpan.FromSeconds(1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GLabHubReconnectPolicy(jitterRatio: 1.5));
        }
    }
}
