using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Foundation.GLabHub;
using UnityEditor;
using UnityEngine;

namespace Foundation.GLabHubEditor
{
    /// <summary>
    /// Discord: channel list, messages kept live by subscription, posting, replies and reactions.
    /// </summary>
    public sealed class GLabHubDiscordTab : IGLabHubWindowTab
    {
        const int MaxKeptMessages = 200;
        static readonly string[] QuickReactions = { "👍", "✅", "👀", "🎉", "❓" };

        readonly Action _repaint;
        readonly GLabHubAsyncOperation _op;
        readonly List<GLabHubDiscordMessage> _messages = new List<GLabHubDiscordMessage>();

        List<GLabHubDiscordChannel> _channels = new List<GLabHubDiscordChannel>();
        GLabHubDiscordChannel _channel;
        GLabHubDiscordMessage _replyTo;
        GLabHubClient _boundClient;
        string _draft = string.Empty;
        Vector2 _channelScroll;
        Vector2 _messageScroll;

        public GLabHubDiscordTab(Action repaint)
        {
            _repaint = repaint;
            _op = new GLabHubAsyncOperation(repaint);
        }

        public string Title => "Discord";

        public void OnShow()
        {
            if (!GLabHubEditorSession.IsConnected) return;
            Bind(GLabHubEditorSession.Client);
            if (_channels.Count == 0) _op.Run(LoadChannelsAsync);
        }

        public void OnHide()
        {
            if (_boundClient != null && _channel != null && GLabHubEditorSession.IsConnected)
            {
                UnsubscribeQuietly(_boundClient, _channel.Id).Forget();
            }
            Unbind();
        }

        public void OnGUI()
        {
            if (!GLabHubEditorGui.RequireConnection()) return;
            if (!ReferenceEquals(_boundClient, GLabHubEditorSession.Client)) OnShow();

            using (new EditorGUILayout.HorizontalScope())
            {
                DrawChannels();
                using (new EditorGUILayout.VerticalScope())
                {
                    DrawMessages();
                    DrawComposer();
                }
            }
            GLabHubEditorGui.DrawOperation(_op);
        }

        void DrawChannels()
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(180)))
            {
                if (GUILayout.Button("チャンネル更新")) _op.Run(LoadChannelsAsync);
                _channelScroll = EditorGUILayout.BeginScrollView(_channelScroll);
                foreach (var ch in _channels)
                {
                    var prefix = ch.Kind == "thread" ? "  └ " : "# ";
                    var selected = _channel != null && _channel.Id == ch.Id;
                    if (GUILayout.Toggle(selected, prefix + ch.Name, EditorStyles.toolbarButton) && !selected)
                    {
                        SelectChannel(ch);
                    }
                }
                EditorGUILayout.EndScrollView();
            }
        }

        void DrawMessages()
        {
            if (_channel == null)
            {
                EditorGUILayout.HelpBox("左からチャンネルを選んでください。", MessageType.Info);
                return;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("# " + _channel.Name, EditorStyles.boldLabel);
                if (GUILayout.Button("さらに読み込む", GUILayout.Width(100))) _op.Run(LoadOlderAsync);
            }

            _messageScroll = EditorGUILayout.BeginScrollView(_messageScroll, GUILayout.ExpandHeight(true));
            foreach (var m in _messages)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField($"{m.AuthorName}  {m.CreatedAt}", EditorStyles.miniBoldLabel);
                        if (GUILayout.Button("返信", EditorStyles.miniButton, GUILayout.Width(40))) _replyTo = m;
                        foreach (var emoji in QuickReactions)
                        {
                            if (GUILayout.Button(emoji, EditorStyles.miniButton, GUILayout.Width(26)))
                            {
                                var target = m;
                                var e = emoji;
                                _op.Run(() => GLabHubEditorSession.RequireClient().Discord.AddReactionAsync(_channel.Id, target.Id, e), "リアクションしました。");
                            }
                        }
                    }
                    if (!string.IsNullOrEmpty(m.ReplyTo)) EditorGUILayout.LabelField("↪ 返信: " + m.ReplyTo, EditorStyles.miniLabel);
                    EditorGUILayout.SelectableLabel(m.Content ?? string.Empty, EditorStyles.wordWrappedLabel, GUILayout.MinHeight(18));
                    foreach (var a in m.Attachments)
                    {
                        if (GUILayout.Button("📎 " + a.Name, EditorStyles.linkLabel)) Application.OpenURL(a.Url);
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }

        void DrawComposer()
        {
            if (_channel == null) return;

            if (_replyTo != null)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField($"↪ {_replyTo.AuthorName} へ返信", EditorStyles.miniLabel);
                    if (GUILayout.Button("×", EditorStyles.miniButton, GUILayout.Width(20))) _replyTo = null;
                }
            }

            _draft = EditorGUILayout.TextArea(_draft, GUILayout.MinHeight(48));
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"{_draft.Length}/{GLabHubDiscordApi.MaxContentLength}", EditorStyles.miniLabel);
                var canPost = !_op.IsBusy && !string.IsNullOrWhiteSpace(_draft) && _draft.Length <= GLabHubDiscordApi.MaxContentLength;
                using (new EditorGUI.DisabledScope(!canPost))
                {
                    if (GUILayout.Button("投稿", GUILayout.Width(80))) _op.Run(PostAsync, "投稿しました。");
                }
            }
        }

        void SelectChannel(GLabHubDiscordChannel channel)
        {
            var client = GLabHubEditorSession.RequireClient();
            var previous = _channel;
            _channel = channel;
            _replyTo = null;
            _messages.Clear();
            _op.Run(async () =>
            {
                if (previous != null) await UnsubscribeQuietly(client, previous.Id);
                await client.Discord.SubscribeAsync(channel.Id);
                var latest = await client.Discord.ListMessagesAsync(channel.Id);
                _messages.Clear();
                AddOldestFirst(latest);
                _messageScroll.y = float.MaxValue;
            });
        }

        async UniTask LoadChannelsAsync()
        {
            _channels = await GLabHubEditorSession.RequireClient().Discord.ListChannelsAsync();
        }

        async UniTask LoadOlderAsync()
        {
            if (_channel == null || _messages.Count == 0) return;
            var older = await GLabHubEditorSession.RequireClient().Discord.ListMessagesAsync(_channel.Id, before: _messages[0].Id);
            SortOldestFirst(older);
            _messages.InsertRange(0, older);
        }

        async UniTask PostAsync()
        {
            var content = _draft;
            var replyTo = _replyTo?.Id;
            await GLabHubEditorSession.RequireClient().Discord.PostAsync(_channel.Id, content, replyTo);
            _draft = string.Empty;
            _replyTo = null;
        }

        void OnMessage(GLabHubDiscordMessage message)
        {
            if (_channel == null) return;
            if (!string.IsNullOrEmpty(message.ChannelId) && message.ChannelId != _channel.Id) return;
            if (_messages.Exists(m => m.Id == message.Id)) return;

            _messages.Add(message);
            if (_messages.Count > MaxKeptMessages) _messages.RemoveRange(0, _messages.Count - MaxKeptMessages);
            _messageScroll.y = float.MaxValue;
            _repaint?.Invoke();
        }

        void AddOldestFirst(List<GLabHubDiscordMessage> batch)
        {
            var copy = new List<GLabHubDiscordMessage>(batch);
            SortOldestFirst(copy);
            _messages.AddRange(copy);
        }

        /// <summary>ISO-8601 timestamps sort lexicographically; the Hub's page order is not assumed.</summary>
        static void SortOldestFirst(List<GLabHubDiscordMessage> list)
        {
            list.Sort((a, b) => string.CompareOrdinal(a.CreatedAt, b.CreatedAt));
        }

        void Bind(GLabHubClient client)
        {
            if (ReferenceEquals(_boundClient, client)) return;
            Unbind();
            _boundClient = client;
            _channels.Clear();
            _channel = null;
            _messages.Clear();
            client.Discord.MessageReceived += OnMessage;
        }

        void Unbind()
        {
            if (_boundClient != null) _boundClient.Discord.MessageReceived -= OnMessage;
            _boundClient = null;
        }

        static async UniTask UnsubscribeQuietly(GLabHubClient client, string channelId)
        {
            try
            {
                await client.Discord.UnsubscribeAsync(channelId);
            }
            catch (GLabHubException e)
            {
                // Leaving a channel view must not fail the UI; the Hub drops subscriptions on disconnect anyway.
                Debug.LogWarning($"[GLabHub] unsubscribe {channelId} failed: {e.Message}");
            }
        }
    }
}
