using System;
using System.Collections.Generic;
using System.Text;

namespace Foundation.GLabHub
{
    /// <summary>
    /// Encodes outgoing request / auth frames and decodes incoming result / error / event frames.
    /// Pure functions (no I/O) — the main EditMode test target for message serialization.
    /// </summary>
    public static class GLabHubFrameCodec
    {
        /// <summary><c>{"v":1,"id":"...","type":"&lt;method&gt;","payload":{...}}</c></summary>
        public static string EncodeRequest(string id, string method, IDictionary<string, object> payload)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id is required", nameof(id));
            if (string.IsNullOrEmpty(method)) throw new ArgumentException("method is required", nameof(method));

            var frame = new Dictionary<string, object>
            {
                ["v"] = GLabHubProtocol.Version,
                ["id"] = id,
                ["type"] = method,
                ["payload"] = payload ?? new Dictionary<string, object>(),
            };
            return GLabHubJsonWriter.Write(frame);
        }

        /// <summary><c>{"v":1,"type":"auth","payload":{"token":"..."}}</c> (for clients that cannot send headers).</summary>
        public static string EncodeAuth(string token)
        {
            if (string.IsNullOrEmpty(token)) throw new ArgumentException("token is required", nameof(token));

            var frame = new Dictionary<string, object>
            {
                ["v"] = GLabHubProtocol.Version,
                ["type"] = GLabHubFrameTypes.Auth,
                ["payload"] = new Dictionary<string, object> { ["token"] = token },
            };
            return GLabHubJsonWriter.Write(frame);
        }

        /// <summary>UTF-8 byte size of a text frame, checked against <see cref="GLabHubProtocol.MaxFrameBytes"/>.</summary>
        public static int ByteSize(string frame)
        {
            return Encoding.UTF8.GetByteCount(frame);
        }

        /// <summary>
        /// Decodes an incoming frame. Returns false for non-JSON or non-object input.
        /// </summary>
        public static bool TryDecode(string text, out GLabHubFrame frame)
        {
            frame = null;
            Dictionary<string, object> root;
            try
            {
                root = GLabHubJsonReader.ParseObject(text);
            }
            catch (FormatException)
            {
                return false;
            }

            var type = GLabHubJsonAccess.Str(root, "type");
            var payload = GLabHubJsonAccess.Obj(root, "payload") ?? new Dictionary<string, object>();
            frame = new GLabHubFrame
            {
                Version = (int)GLabHubJsonAccess.Num(root, "v"),
                Id = GLabHubJsonAccess.Str(root, "id"),
                Type = type,
            };

            switch (type)
            {
                case GLabHubFrameTypes.Result:
                    frame.Kind = GLabHubFrameKind.Result;
                    frame.Payload = payload;
                    break;
                case GLabHubFrameTypes.Error:
                    frame.Kind = GLabHubFrameKind.Error;
                    frame.Payload = payload;
                    frame.ErrorWireCode = GLabHubJsonAccess.Str(payload, "code");
                    frame.ErrorCode = GLabHubErrorCodes.FromWire(frame.ErrorWireCode);
                    frame.ErrorMessage = GLabHubJsonAccess.Str(payload, "message");
                    break;
                case GLabHubFrameTypes.Event:
                    frame.Kind = GLabHubFrameKind.Event;
                    frame.Payload = payload;
                    frame.EventName = GLabHubJsonAccess.Str(payload, "event");
                    frame.EventData = GLabHubJsonAccess.Obj(payload, "data") ?? new Dictionary<string, object>();
                    break;
                default:
                    frame.Kind = GLabHubFrameKind.Unknown;
                    frame.Payload = payload;
                    break;
            }
            return true;
        }
    }
}
