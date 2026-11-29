using System;
using System.Collections.Generic;
using System.Threading;
using Foundation.GLabHub;
using NUnit.Framework;

namespace Foundation.Tests.Editor.GLabHub
{
    /// <summary>Request id correlation.</summary>
    public class GLabHubPendingRequestsTests
    {
        static readonly TimeSpan Long = TimeSpan.FromMinutes(1);

        static GLabHubFrame Result(string id, string value)
        {
            return new GLabHubFrame
            {
                Kind = GLabHubFrameKind.Result,
                Id = id,
                Payload = new Dictionary<string, object> { ["value"] = value },
            };
        }

        [Test]
        public void Complete_ResolvesOnlyTheMatchingId()
        {
            var pending = new GLabHubPendingRequests();
            var a = pending.Register("a", "m", Long);
            var b = pending.Register("b", "m", Long);

            Assert.IsTrue(pending.Complete(Result("b", "B")));

            Assert.IsTrue(b.Wait(1000));
            Assert.AreEqual("B", b.Result["value"]);
            Assert.IsFalse(a.IsCompleted);
            Assert.AreEqual(1, pending.Count);
        }

        [Test]
        public void Complete_OutOfOrderRepliesGoToTheirRequests()
        {
            var pending = new GLabHubPendingRequests();
            var first = pending.Register("1", "m", Long);
            var second = pending.Register("2", "m", Long);

            pending.Complete(Result("2", "two"));
            pending.Complete(Result("1", "one"));

            Assert.AreEqual("one", first.Result["value"]);
            Assert.AreEqual("two", second.Result["value"]);
        }

        [Test]
        public void Complete_ErrorFrameFailsWithMappedCode()
        {
            var pending = new GLabHubPendingRequests();
            var task = pending.Register("a", "m", Long);

            pending.Complete(new GLabHubFrame
            {
                Kind = GLabHubFrameKind.Error,
                Id = "a",
                ErrorCode = GLabHubErrorCode.Forbidden,
                ErrorWireCode = "forbidden",
                ErrorMessage = "no",
            });

            var e = Assert.Throws<AggregateException>(() => task.Wait(1000));
            var hub = (GLabHubException)e.InnerException;
            Assert.AreEqual(GLabHubErrorCode.Forbidden, hub.Code);
        }

        [Test]
        public void Complete_UnknownIdIsIgnored()
        {
            var pending = new GLabHubPendingRequests();
            Assert.IsFalse(pending.Complete(Result("nobody", "x")));
        }

        [Test]
        public void Register_DuplicateIdThrows()
        {
            var pending = new GLabHubPendingRequests();
            pending.Register("a", "m", Long);
            Assert.Throws<InvalidOperationException>(() => pending.Register("a", "m", Long));
        }

        [Test]
        public void Register_TimesOut()
        {
            var pending = new GLabHubPendingRequests();
            var task = pending.Register("a", "hub.whoami", TimeSpan.FromMilliseconds(50));

            var e = Assert.Throws<AggregateException>(() => task.Wait(5000));
            Assert.AreEqual(GLabHubErrorCode.Timeout, ((GLabHubException)e.InnerException).Code);
            Assert.AreEqual(0, pending.Count);

            // A reply that arrives after the timeout is dropped.
            Assert.IsFalse(pending.Complete(Result("a", "late")));
        }

        [Test]
        public void FailAll_FailsEveryPendingRequest()
        {
            var pending = new GLabHubPendingRequests();
            var a = pending.Register("a", "m", Long);
            var b = pending.Register("b", "m", Long);

            pending.FailAll(GLabHubErrorCode.Disconnected, "gone");

            foreach (var task in new[] { a, b })
            {
                var e = Assert.Throws<AggregateException>(() => task.Wait(1000));
                Assert.AreEqual(GLabHubErrorCode.Disconnected, ((GLabHubException)e.InnerException).Code);
            }
            Assert.AreEqual(0, pending.Count);
        }

        [Test]
        public void Fail_CancelsOneRequest()
        {
            var pending = new GLabHubPendingRequests();
            var task = pending.Register("a", "m", Long);

            Assert.IsTrue(pending.Fail("a", new OperationCanceledException(CancellationToken.None)));
            Assert.Throws<AggregateException>(() => task.Wait(1000));
        }
    }
}
