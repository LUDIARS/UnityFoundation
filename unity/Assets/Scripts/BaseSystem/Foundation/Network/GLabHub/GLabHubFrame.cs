using System.Collections.Generic;

namespace Foundation.GLabHub
{
    /// <summary>Kind of an incoming frame.</summary>
    public enum GLabHubFrameKind
    {
        Result,
        Error,
        Event,
        /// <summary>Well-formed JSON whose <c>type</c> the client does not handle.</summary>
        Unknown,
    }

    /// <summary>An incoming frame after decoding (see <see cref="GLabHubFrameCodec"/>).</summary>
    public sealed class GLabHubFrame
    {
        public GLabHubFrameKind Kind;
        public int Version;
        public string Id;
        public string Type;

        /// <summary>Result payload (Result) or raw payload (Unknown).</summary>
        public Dictionary<string, object> Payload;

        /// <summary>Error frame contents (Error only).</summary>
        public GLabHubErrorCode ErrorCode;
        public string ErrorWireCode;
        public string ErrorMessage;

        /// <summary>Event frame contents (Event only).</summary>
        public string EventName;
        public Dictionary<string, object> EventData;

        public GLabHubException ToException()
        {
            return new GLabHubException(ErrorCode, ErrorMessage, ErrorWireCode);
        }
    }
}
