using System;
using System.Collections.Generic;
using Foundation.GLabHub;
using NUnit.Framework;

namespace Foundation.Tests.Editor.GLabHub
{
    public class GLabHubJsonTests
    {
        [Test]
        public void Parse_ReadsNestedTree()
        {
            var root = GLabHubJsonReader.ParseObject(
                "{\"a\":1,\"b\":[true,false,null],\"c\":{\"d\":\"x\"},\"e\":-2.5e1}");

            Assert.AreEqual(1d, root["a"]);
            CollectionAssert.AreEqual(new object[] { true, false, null }, (List<object>)root["b"]);
            Assert.AreEqual("x", ((Dictionary<string, object>)root["c"])["d"]);
            Assert.AreEqual(-25d, root["e"]);
        }

        [Test]
        public void Parse_DecodesEscapesAndUnicode()
        {
            var root = GLabHubJsonReader.ParseObject("{\"s\":\"a\\\"b\\\\c\\n\\u3042\\/\"}");
            Assert.AreEqual("a\"b\\c\nあ/", root["s"]);
        }

        [TestCase("{")]
        [TestCase("{\"a\":}")]
        [TestCase("[1,]")]
        [TestCase("{\"a\":1} trailing")]
        [TestCase("\"unterminated")]
        public void Parse_RejectsMalformed(string json)
        {
            Assert.Throws<FormatException>(() => GLabHubJsonReader.Parse(json));
        }

        [Test]
        public void Write_RoundTripsThroughReader()
        {
            var original = new Dictionary<string, object>
            {
                ["text"] = "改行\nと\"引用\"と\\と\t",
                ["int"] = 42,
                ["real"] = 0.25,
                ["flag"] = true,
                ["none"] = null,
                ["list"] = new List<object> { "x", 1, new Dictionary<string, object> { ["k"] = "v" } },
            };

            var parsed = GLabHubJsonReader.ParseObject(GLabHubJsonWriter.Write(original));

            Assert.AreEqual(original["text"], parsed["text"]);
            Assert.AreEqual(42d, parsed["int"]);
            Assert.AreEqual(0.25d, parsed["real"]);
            Assert.AreEqual(true, parsed["flag"]);
            Assert.IsNull(parsed["none"]);
            var list = (List<object>)parsed["list"];
            Assert.AreEqual("v", ((Dictionary<string, object>)list[2])["k"]);
        }

        [Test]
        public void Write_IntegralDoublesHaveNoFraction()
        {
            Assert.AreEqual("[1,1.5]", GLabHubJsonWriter.Write(new List<object> { 1d, 1.5d }));
        }

        [Test]
        public void Write_EscapesControlCharacters()
        {
            Assert.AreEqual("\"\\u0001\"", GLabHubJsonWriter.Write("\u0001"));
        }
    }
}
