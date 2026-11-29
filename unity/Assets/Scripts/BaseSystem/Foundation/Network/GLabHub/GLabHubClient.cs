using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Foundation.GLabHub
{
    /// <summary>
    /// Entry point for GLab-UnityHub. Owns a <see cref="GLabHubConnection"/> and exposes the typed
    /// API groups (<see cref="Discord"/>, <see cref="Notion"/> ...). Create on the Unity main thread:
    /// results and events are delivered there.
    /// <code>
    /// var client = new GLabHubClient(new GLabHubConnectionOptions { Url = url, Token = token });
    /// await client.ConnectAsync();
    /// var me = await client.Hub.WhoAmIAsync();
    /// await client.Discord.PostAsync(channelId, "hello from Unity");
    /// </code>
    /// </summary>
    public sealed class GLabHubClient : IGLabHubInvoker, IDisposable
    {
        readonly GLabHubConnection _connection;
        readonly GLabHubEventRouter _events = new GLabHubEventRouter();

        public GLabHubHubApi Hub { get; }
        public GLabHubDiscordApi Discord { get; }
        public GLabHubBreviariumApi Breviarium { get; }
        public GLabHubNotionApi Notion { get; }
        public GLabHubMelpomeneApi Melpomene { get; }
        public GLabHubSprintApi Sprint { get; }
        public GLabHubCalliopeApi Calliope { get; }
        public GLabHubSpecApi Spec { get; }

        /// <summary>Raised on the main thread when the connection state changes.</summary>
        public event Action<GLabHubConnectionState> StateChanged;

        public event Action Connected;

        public GLabHubConnectionState State => _connection.State;

        public GLabHubException LastError => _connection.LastError;

        public Uri Url { get; }

        /// <param name="dispatcher">Defaults to the current SynchronizationContext (main thread).</param>
        /// <param name="transportFactory">Defaults to <see cref="GLabHubClientWebSocketTransport"/>.</param>
        public GLabHubClient(
            GLabHubConnectionOptions options,
            IGLabHubDispatcher dispatcher = null,
            Func<IGLabHubTransport> transportFactory = null)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            Url = options.Url;
            _connection = new GLabHubConnection(
                options,
                transportFactory ?? (() => new GLabHubClientWebSocketTransport()),
                dispatcher ?? GLabHubSynchronizationContextDispatcher.CaptureCurrent());

            _connection.StateChanged += s => StateChanged?.Invoke(s);
            _connection.Connected += () => Connected?.Invoke();
            _connection.EventReceived += _events.Dispatch;

            Hub = new GLabHubHubApi(this);
            Discord = new GLabHubDiscordApi(this);
            Breviarium = new GLabHubBreviariumApi(this);
            Notion = new GLabHubNotionApi(this);
            Melpomene = new GLabHubMelpomeneApi(this);
            Sprint = new GLabHubSprintApi(this);
            Calliope = new GLabHubCalliopeApi(this);
            Spec = new GLabHubSpecApi(this);
        }

        public UniTask ConnectAsync(CancellationToken ct = default)
        {
            return _connection.ConnectAsync(ct).AsUniTask();
        }

        public UniTask<Dictionary<string, object>> InvokeAsync(string method, IDictionary<string, object> payload, CancellationToken ct = default)
        {
            return _connection.InvokeAsync(method, payload, ct).AsUniTask();
        }

        public IDisposable OnEvent(string eventName, Action<Dictionary<string, object>> handler)
        {
            return _events.Subscribe(eventName, handler);
        }

        public void Dispose()
        {
            _connection.Dispose();
        }
    }
}
