using System;
using System.Collections.Generic;
using System.Text;
using Foundation.GLabHub;
using Foundation.Melpomene;
using NUnit.Framework;

namespace Foundation.Tests.Editor
{
    public class MelpomeneGLabHubReportBuilderTests
    {
        static MelpomeneReportTicket Ticket()
        {
            return new MelpomeneReportTicket
            {
                title = "落ちる",
                description = "ボス戦で落ちる",
                category = MelpomeneRuntimeCategory.Bug,
                priority = MelpomeneRuntimePriority.High,
            };
        }

        [Test]
        public void Build_MatchesContractShape()
        {
            var logs = new List<MelpomeneLogAttachment> { new MelpomeneLogAttachment("runtime.log", "hello\n") };
            var json = MelpomeneGLabHubReportBuilder.Build(Ticket(), new[] { "melpomene", "high" }, "LUDIARS/Example", logs);
            var root = GLabHubJsonReader.ParseObject(json);

            Assert.AreEqual("[Melpomene] 落ちる", root["title"]);
            StringAssert.Contains("ボス戦で落ちる", (string)root["body"]);
            Assert.AreEqual("Bug", root["category"]);
            Assert.AreEqual("High", root["priority"]);
            Assert.AreEqual("LUDIARS/Example", root["repo"]);
            CollectionAssert.AreEqual(new object[] { "melpomene", "high" }, (List<object>)root["labels"]);

            var log = (Dictionary<string, object>)((List<object>)root["logs"])[0];
            Assert.AreEqual("runtime.log", log["name"]);
            Assert.AreEqual("hello\n", Encoding.UTF8.GetString(Convert.FromBase64String((string)log["contentBase64"])));
        }

        [Test]
        public void Build_WithoutLogsSendsEmptyArray()
        {
            var root = GLabHubJsonReader.ParseObject(MelpomeneGLabHubReportBuilder.Build(Ticket(), null, "o/r", null));
            Assert.AreEqual(0, ((List<object>)root["logs"]).Count);
        }

        [Test]
        public void Build_StaysWithinSizeLimitKeepingNewestLines()
        {
            var sb = new StringBuilder();
            for (var i = 0; i < 5000; i++) sb.Append("line-").Append(i.ToString("D5")).Append('\n');
            var logs = new List<MelpomeneLogAttachment> { new MelpomeneLogAttachment("runtime.log", sb.ToString()) };

            const int limit = 32 * 1024;
            var json = MelpomeneGLabHubReportBuilder.Build(Ticket(), null, "o/r", logs, limit);

            Assert.LessOrEqual(Encoding.UTF8.GetByteCount(json), limit);
            var root = GLabHubJsonReader.ParseObject(json);
            var encoded = (string)((Dictionary<string, object>)((List<object>)root["logs"])[0])["contentBase64"];
            var text = Encoding.UTF8.GetString(Convert.FromBase64String(encoded));
            StringAssert.StartsWith(MelpomeneGLabHubReportBuilder.TruncatedMarker, text);
            StringAssert.EndsWith("line-04999\n", text);
            StringAssert.DoesNotContain("line-00000", text);
        }

        [Test]
        public void FitToBudget_DoesNotMutateInput()
        {
            var original = new MelpomeneLogAttachment("a", new string('x', 10000));
            MelpomeneGLabHubReportBuilder.FitToBudget(new List<MelpomeneLogAttachment> { original }, 100);
            Assert.AreEqual(10000, original.Content.Length);
        }

        [Test]
        public void ParseIssueNumber_ReadsTrailingNumber()
        {
            Assert.AreEqual(42, MelpomeneGLabHubTarget.ParseIssueNumber("https://github.com/o/r/issues/42"));
            Assert.AreEqual(0, MelpomeneGLabHubTarget.ParseIssueNumber("https://example.test/x"));
        }
    }
}
