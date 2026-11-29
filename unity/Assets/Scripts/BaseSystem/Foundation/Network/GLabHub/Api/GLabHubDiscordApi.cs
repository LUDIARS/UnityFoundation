using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Foundation.GLabHub
{
    /// <summary>
    /// <c>discord.*</c>: channels, messages, posting, reactions and live subscription.
    /// Subscriptions are remembered and re-sent after every reconnect, so callers subscribe once.
    /// </summary>
    public sealed class GLabHubDiscordApi
    {
        /// <summary>Contract limits.</summary>
        public const int MaxListLimit = 50;
        public const int MaxContentLength = 2000;

        readonly IGLabHubInvoker _invoker;
        readonly HashSet<string> _subscribed = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Raised on the main thread for every <c>discord.message</c> event.</summary>
        public event Action<GLabHubDiscordMessage> MessageReceived;

        public IReadOnlyCollection<string> SubscribedChannels => _subscribed;

        public GLabHubDiscordApi(IGLabHubInvoker invoker)
        {
            _invoker = invoker ?? throw new ArgumentNullException(nameof(invoker));
            _invoker.OnEvent(GLabHubEvents.DiscordMessage, data => MessageReceived?.Invoke(GLabHubDiscordMessage.FromJson(data)));
            _invoker.Connected += () => ResubscribeAsync().Forget();
        }

        public async UniTask<List<GLabHubDiscordChannel>> ListChannelsAsync(CancellationToken ct = default)
        {
            var result = await _invoker.InvokeAsync(GLabHubMethods.DiscordChannelsList, null, ct);
            return GLabHubJsonAccess.ObjList(result, "channels", GLabHubDiscordChannel.FromJson);
        }

        /// <param name="before">Message id to page backwards from; null for the latest.</param>
        public async UniTask<List<GLabHubDiscordMessage>> ListMessagesAsync(string channelId, string before = null, int limit = MaxListLimit, CancellationToken ct = default)
        {
            RequireId(channelId, nameof(channelId));
            if (limit < 1 || limit > MaxListLimit) throw new ArgumentOutOfRangeException(nameof(limit), $"limit must be 1..{MaxListLimit}");

            var payload = new Dictionary<string, object> { ["channelId"] = channelId, ["limit"] = limit };
            if (!string.IsNullOrEmpty(before)) payload["before"] = before;

            var result = await _invoker.InvokeAsync(GLabHubMethods.DiscordMessagesList, payload, ct);
            var messages = GLabHubJsonAccess.ObjList(result, "messages", GLabHubDiscordMessage.FromJson);
            foreach (var m in messages) m.ChannelId = m.ChannelId ?? channelId;
            return messages;
        }

        /// <summary>Posts as the token owner (Hub uses a webhook with their name/icon). Returns the message id.</summary>
        public async UniTask<string> PostAsync(string channelId, string content, string replyTo = null, CancellationToken ct = default)
        {
            RequireId(channelId, nameof(channelId));
            if (string.IsNullOrWhiteSpace(content)) throw new ArgumentException("content is empty", nameof(content));
            if (content.Length > MaxContentLength) throw new ArgumentException($"content exceeds {MaxContentLength} characters", nameof(content));

            var payload = new Dictionary<string, object> { ["channelId"] = channelId, ["content"] = content };
            if (!string.IsNullOrEmpty(replyTo)) payload["replyTo"] = replyTo;

            var result = await _invoker.InvokeAsync(GLabHubMethods.DiscordMessagesPost, payload, ct);
            return GLabHubJsonAccess.Str(result, "messageId");
        }

        public async UniTask AddReactionAsync(string channelId, string messageId, string emoji, CancellationToken ct = default)
        {
            RequireId(channelId, nameof(channelId));
            RequireId(messageId, nameof(messageId));
            if (string.IsNullOrEmpty(emoji)) throw new ArgumentException("emoji is required", nameof(emoji));

            var payload = new Dictionary<string, object> { ["channelId"] = channelId, ["messageId"] = messageId, ["emoji"] = emoji };
            await _invoker.InvokeAsync(GLabHubMethods.DiscordReactionsAdd, payload, ct);
        }

        public async UniTask SubscribeAsync(string channelId, CancellationToken ct = default)
        {
            RequireId(channelId, nameof(channelId));
            await _invoker.InvokeAsync(GLabHubMethods.DiscordSubscribe, ChannelPayload(channelId), ct);
            _subscribed.Add(channelId);
        }

        public async UniTask UnsubscribeAsync(string channelId, CancellationToken ct = default)
        {
            RequireId(channelId, nameof(channelId));
            _subscribed.Remove(channelId);
            await _invoker.InvokeAsync(GLabHubMethods.DiscordUnsubscribe, ChannelPayload(channelId), ct);
        }

        async UniTaskVoid ResubscribeAsync()
        {
            foreach (var channelId in new List<string>(_subscribed))
            {
                try
                {
                    await _invoker.InvokeAsync(GLabHubMethods.DiscordSubscribe, ChannelPayload(channelId));
                }
                catch (GLabHubException e)
                {
                    // Lost access to the channel meanwhile: drop it instead of retrying forever.
                    if (e.Code == GLabHubErrorCode.Forbidden || e.Code == GLabHubErrorCode.NotFound) _subscribed.Remove(channelId);
                    UnityEngine.Debug.LogWarning($"[GLabHub] Re-subscribe to {channelId} failed: {e.Message}");
                }
            }
        }

        static Dictionary<string, object> ChannelPayload(string channelId)
        {
            return new Dictionary<string, object> { ["channelId"] = channelId };
        }

        static void RequireId(string value, string name)
        {
            if (string.IsNullOrEmpty(value)) throw new ArgumentException($"{name} is required", name);
        }
    }
}
