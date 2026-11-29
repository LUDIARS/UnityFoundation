using System.Collections.Generic;
using Foundation.GLabHub;
using NUnit.Framework;

namespace Foundation.Tests.Editor.GLabHub
{
    /// <summary>Message serialization against contract v1.</summary>
    public class GLabHubFrameCodecTests
    {
        [Test]
        public void EncodeRequest_MatchesContractShape()
        {
            var json = GLabHubFrameCodec.EncodeRequest("id-1", GLabHubMethods.DiscordMessagesPost,
                new Dictionary<string, object> { ["channelId"] = "123", ["content"] = "hi" });

            Assert.AreEqual(
                "{\"v\":1,\"id\":\"id-1\",\"type\":\"discord.messages.post\",\"payload\":{\"channelId\":\"123\",\"content\":\"hi\"}}",
                json);
        }

        [Test]
        public void EncodeRequest_NullPayloadBecomesEmptyObject()
        {
            var json = GLabHubFrameCodec.EncodeRequest("x", GLabHubMethods.HubWhoAmI, null);
            Assert.AreEqual("{\"v\":1,\"id\":\"x\",\"type\":\"hub.whoami\",\"payload\":{}}", json);
        }

        [Test]
        public void EncodeAuth_MatchesContractShape()
        {
            var token = GLabHubTestTokens.NewToken();
            var root = GLabHubJsonReader.ParseObject(GLabHubFrameCodec.EncodeAuth(token));

            Assert.AreEqual(1d, root["v"]);
            Assert.AreEqual("auth", root["type"]);
            Assert.IsFalse(root.ContainsKey("id"));
            Assert.AreEqual(token, ((Dictionary<string, object>)root["payload"])["token"]);
        }

        [Test]
        public void Decode_Result()
        {
            Assert.IsTrue(GLabHubFrameCodec.TryDecode("{\"v\":1,\"id\":\"a\",\"type\":\"result\",\"payload\":{\"messageId\":\"m1\"}}", out var f));
            Assert.AreEqual(GLabHubFrameKind.Result, f.Kind);
            Assert.AreEqual("a", f.Id);
            Assert.AreEqual("m1", f.Payload["messageId"]);
        }

        [Test]
        public void Decode_ErrorMapsCode()
        {
            Assert.IsTrue(GLabHubFrameCodec.TryDecode(
                "{\"v\":1,\"id\":\"a\",\"type\":\"error\",\"payload\":{\"code\":\"rate_limited\",\"message\":\"slow down\"}}", out var f));
            Assert.AreEqual(GLabHubFrameKind.Error, f.Kind);
            Assert.AreEqual(GLabHubErrorCode.RateLimited, f.ErrorCode);
            Assert.AreEqual("slow down", f.ErrorMessage);

            var e = f.ToException();
            Assert.AreEqual(GLabHubErrorCode.RateLimited, e.Code);
            Assert.AreEqual("rate_limited", e.WireCode);
        }

        [Test]
        public void Decode_Event()
        {
            Assert.IsTrue(GLabHubFrameCodec.TryDecode(
                "{\"v\":1,\"type\":\"event\",\"payload\":{\"event\":\"discord.message\",\"data\":{\"id\":\"m\",\"content\":\"yo\"}}}", out var f));
            Assert.AreEqual(GLabHubFrameKind.Event, f.Kind);
            Assert.IsNull(f.Id);
            Assert.AreEqual(GLabHubEvents.DiscordMessage, f.EventName);
            Assert.AreEqual("yo", f.EventData["content"]);
        }

        [Test]
        public void Decode_UnknownTypeIsKeptAsUnknown()
        {
            Assert.IsTrue(GLabHubFrameCodec.TryDecode("{\"v\":1,\"type\":\"future.thing\",\"payload\":{}}", out var f));
            Assert.AreEqual(GLabHubFrameKind.Unknown, f.Kind);
        }

        [TestCase("not json")]
        [TestCase("[1,2]")]
        public void Decode_RejectsNonObject(string text)
        {
            Assert.IsFalse(GLabHubFrameCodec.TryDecode(text, out _));
        }

        [Test]
        public void ByteSize_CountsUtf8()
        {
            Assert.AreEqual(3, GLabHubFrameCodec.ByteSize("あ"));
        }
    }
}
