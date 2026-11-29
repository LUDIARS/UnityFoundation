using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Foundation.GLabHub;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Foundation.Tests.Editor.GLabHub
{
    /// <summary>
    /// <see cref="GLabHubConnection"/> against an in-memory transport: both auth paths, id correlation,
    /// event delivery through the dispatcher, terminal closes and reconnect backoff.
    /// UnityTest + polling so nothing blocks the Editor main thread.
    /// </summary>
    public class GLabHubConnectionTests
    {
        const int MaxFrames = 600;

        readonly List<FakeGLabHubTransport> _transports = new List<FakeGLabHubTransport>();
        readonly List<TimeSpan> _delays = new List<TimeSpan>();
        GLabHubQueueDispatcher _dispatcher;
        GLabHubConnection _connection;
        string _token;
        int _nextId;
        int _failNextConnects;

        [SetUp]
        public void SetUp()
        {
            _transports.Clear();
            _delays.Clear();
            _dispatcher = new GLabHubQueueDispatcher();
            _token = GLabHubTestTokens.NewToken();
            _nextId = 0;
            _failNextConnects = 0;
        }

        [TearDown]
        public void TearDown()
        {
            _connection?.Dispose();
            _connection = null;
        }

        GLabHubConnection Create(GLabHubAuthMode mode = GLabHubAuthMode.Header, bool autoReconnect = true)
        {
            var options = new GLabHubConnectionOptions
            {
                Url = new Uri("wss://hub.example.test/v1/glab-unity/ws"),
                Token = _token,
                AuthMode = mode,
                AutoReconnect = autoReconnect,
                RequestTimeout = TimeSpan.FromSeconds(10),
                ReconnectPolicy = new GLabHubReconnectPolicy(jitterRatio: 0),
                IdGenerator = () => "req-" + Interlocked.Increment(ref _nextId),
            };

            _connection = new GLabHubConnection(
                options,
                () =>
                {
                    var t = new FakeGLabHubTransport();
                    if (_failNextConnects > 0)
                    {
                        _failNextConnects--;
                        t.FailConnect = true;
                    }
                    lock (_transports) _transports.Add(t);
                    return t;
                },
                _dispatcher,
                (delay, ct) =>
                {
                    lock (_delays) _delays.Add(delay);
                    return Task.CompletedTask;
                });
            return _connection;
        }

        FakeGLabHubTransport Transport(int index)
        {
            lock (_transports) return _transports[index];
        }

        int TransportCount
        {
            get
            {
                lock (_transports) return _transports.Count;
            }
        }

        static IEnumerator WaitFor(Func<bool> condition, string what)
        {
            for (var i = 0; i < MaxFrames && !condition(); i++) yield return null;
            Assert.IsTrue(condition(), "timed out waiting for " + what);
        }

        static IEnumerator WaitFor(Task task)
        {
            yield return WaitFor(() => task.IsCompleted, "task");
        }

        [UnityTest]
        public IEnumerator HeaderAuth_SendsBearerOnUpgrade()
        {
            var connection = Create(GLabHubAuthMode.Header);
            var connect = connection.ConnectAsync();
            yield return WaitFor(connect);
            Assert.IsNull(connect.Exception);

            var t = Transport(0);
            Assert.AreEqual("Bearer " + _token, t.ConnectHeaders["Authorization"]);
            CollectionAssert.IsEmpty(t.SentSnapshot(), "no auth frame in header mode");
            Assert.AreEqual(GLabHubConnectionState.Connected, connection.State);
        }

        [UnityTest]
        public IEnumerator FrameAuth_SendsAuthFrameFirstAndNoHeader()
        {
            var connection = Create(GLabHubAuthMode.Frame);
            var connect = connection.ConnectAsync();
            yield return WaitFor(connect);
            Assert.IsNull(connect.Exception);

            var t = Transport(0);
            Assert.IsNull(t.ConnectHeaders);
            var sent = t.SentSnapshot();
            Assert.AreEqual(1, sent.Length);
            Assert.AreEqual(GLabHubFrameCodec.EncodeAuth(_token), sent[0]);
        }

        [UnityTest]
        public IEnumerator Invoke_CorrelatesRepliesById()
        {
            var connection = Create();
            yield return WaitFor(connection.ConnectAsync());

            var first = connection.InvokeAsync(GLabHubMethods.HubWhoAmI, null);
            var second = connection.InvokeAsync(GLabHubMethods.HubCapabilities, null);
            yield return WaitFor(() => Transport(0).SentSnapshot().Length == 2, "two requests sent");

            var sent = Transport(0).SentSnapshot();
            StringAssert.Contains("\"id\":\"req-1\"", sent[0]);
            StringAssert.Contains("\"type\":\"hub.whoami\"", sent[0]);
            StringAssert.Contains("\"id\":\"req-2\"", sent[1]);

            // Replies in reverse order.
            Transport(0).PushText("{\"v\":1,\"id\":\"req-2\",\"type\":\"result\",\"payload\":{\"methods\":[\"hub.whoami\"]}}");
            Transport(0).PushText("{\"v\":1,\"id\":\"req-1\",\"type\":\"result\",\"payload\":{\"displayName\":\"neko\"}}");

            yield return WaitFor(first);
            yield return WaitFor(second);
            Assert.AreEqual("neko", first.Result["displayName"]);
            Assert.IsTrue(second.Result.ContainsKey("methods"));
            Assert.AreEqual(0, connection.PendingCount);
        }

        [UnityTest]
        public IEnumerator Invoke_ErrorFrameRaisesMappedException()
        {
            var connection = Create();
            yield return WaitFor(connection.ConnectAsync());

            var call = connection.InvokeAsync(GLabHubMethods.DiscordMessagesPost, new Dictionary<string, object> { ["channelId"] = "c", ["content"] = "x" });
            yield return WaitFor(() => Transport(0).SentSnapshot().Length == 1, "request sent");
            Transport(0).PushText("{\"v\":1,\"id\":\"req-1\",\"type\":\"error\",\"payload\":{\"code\":\"rate_limited\",\"message\":\"too many\"}}");

            yield return WaitFor(call);
            var e = (GLabHubException)call.Exception.InnerException;
            Assert.AreEqual(GLabHubErrorCode.RateLimited, e.Code);
        }

        [UnityTest]
        public IEnumerator Invoke_RejectsFramesOver64KiB()
        {
            var connection = Create();
            yield return WaitFor(connection.ConnectAsync());

            var big = new string('a', GLabHubProtocol.MaxFrameBytes);
            var call = connection.InvokeAsync(GLabHubMethods.DiscordMessagesPost, new Dictionary<string, object> { ["content"] = big });
            yield return WaitFor(call);

            Assert.AreEqual(GLabHubErrorCode.InvalidRequest, ((GLabHubException)call.Exception.InnerException).Code);
            CollectionAssert.IsEmpty(Transport(0).SentSnapshot());
        }

        [UnityTest]
        public IEnumerator Events_AreDeliveredOnlyThroughTheDispatcher()
        {
            var connection = Create();
            yield return WaitFor(connection.ConnectAsync());

            _dispatcher.Pump(); // flush connect-time state callbacks first

            string received = null;
            connection.EventReceived += (name, data) => received = name + ":" + data["content"];

            Transport(0).PushText("{\"v\":1,\"type\":\"event\",\"payload\":{\"event\":\"discord.message\",\"data\":{\"content\":\"hey\"}}}");
            yield return WaitFor(() => _dispatcher.Pending > 0, "event queued");

            // Not delivered until the main thread pumps.
            Assert.IsNull(received);
            _dispatcher.Pump();
            Assert.AreEqual("discord.message:hey", received);
        }

        [UnityTest]
        public IEnumerator Close4403_StopsWithoutReconnectAndFailsPending()
        {
            var connection = Create();
            yield return WaitFor(connection.ConnectAsync());

            var call = connection.InvokeAsync(GLabHubMethods.HubWhoAmI, null);
            yield return WaitFor(() => Transport(0).SentSnapshot().Length == 1, "request sent");
            Transport(0).PushClose(GLabHubProtocol.CloseForbidden, "geo blocked");

            yield return WaitFor(call);
            yield return WaitFor(() => connection.State == GLabHubConnectionState.Stopped, "Stopped");

            Assert.AreEqual(GLabHubErrorCode.Forbidden, ((GLabHubException)call.Exception.InnerException).Code);
            Assert.AreEqual(GLabHubErrorCode.Forbidden, connection.LastError.Code);
            StringAssert.Contains("日本国外からの接続は許可されていません", connection.LastError.Message);
            Assert.AreEqual(1, TransportCount, "no reconnect after 4403");
            CollectionAssert.IsEmpty(_delays);
        }

        [UnityTest]
        public IEnumerator Close4401_StopsWithoutReconnect()
        {
            var connection = Create();
            yield return WaitFor(connection.ConnectAsync());

            Transport(0).PushClose(GLabHubProtocol.CloseUnauthorized);
            yield return WaitFor(() => connection.State == GLabHubConnectionState.Stopped, "Stopped");

            Assert.AreEqual(GLabHubErrorCode.Unauthorized, connection.LastError.Code);
            Assert.AreEqual(1, TransportCount);
        }

        [UnityTest]
        public IEnumerator Drop_ReconnectsWithExponentialBackoff()
        {
            var connection = Create();
            yield return WaitFor(connection.ConnectAsync());

            _dispatcher.Pump(); // flush the initial Connected before counting
            var reconnected = 0;
            connection.Connected += () => reconnected++;

            // Two failed attempts, then success: delays 1 s, 2 s, 4 s.
            _failNextConnects = 2;
            Transport(0).PushClose(1006, "network drop");

            yield return WaitFor(() => TransportCount == 4 && connection.State == GLabHubConnectionState.Connected, "reconnected");
            _dispatcher.Pump();

            lock (_delays)
            {
                CollectionAssert.AreEqual(new[] { TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4) }, _delays);
            }
            Assert.AreEqual(1, reconnected, "Connected raised once for the successful reconnect");
            Assert.IsTrue(Transport(0).Disposed, "old socket released");
        }

        [UnityTest]
        public IEnumerator Drop_PendingRequestsFailWithDisconnected()
        {
            var connection = Create(autoReconnect: false);
            yield return WaitFor(connection.ConnectAsync());

            var call = connection.InvokeAsync(GLabHubMethods.HubWhoAmI, null);
            yield return WaitFor(() => Transport(0).SentSnapshot().Length == 1, "request sent");
            Transport(0).PushClose(1006);

            yield return WaitFor(call);
            Assert.AreEqual(GLabHubErrorCode.Disconnected, ((GLabHubException)call.Exception.InnerException).Code);
            yield return WaitFor(() => connection.State == GLabHubConnectionState.Disconnected, "Disconnected");
        }

        [Test]
        public void Invoke_BeforeConnectThrowsDisconnected()
        {
            var connection = Create();
            var call = connection.InvokeAsync(GLabHubMethods.HubWhoAmI, null);
            var e = Assert.Throws<AggregateException>(() => call.Wait(1000));
            Assert.AreEqual(GLabHubErrorCode.Disconnected, ((GLabHubException)e.InnerException).Code);
        }

        [Test]
        public void Options_ValidateRejectsMissingToken()
        {
            var options = new GLabHubConnectionOptions { Url = new Uri("wss://hub.example.test/v1/glab-unity/ws") };
            Assert.Throws<InvalidOperationException>(options.Validate);
        }
    }
}
