using Foundation.GLabHub;
using NUnit.Framework;

namespace Foundation.Tests.Editor.GLabHub
{
    /// <summary>Result payload → typed model, per contract shapes.</summary>
    public class GLabHubModelsTests
    {
        [Test]
        public void WhoAmI_ReadsContractFields()
        {
            var me = GLabHubWhoAmI.FromJson(GLabHubJsonReader.ParseObject(
                "{\"discordUserId\":\"1\",\"displayName\":\"neko\",\"guildId\":\"g\",\"tokenLabel\":\"pc\",\"expiresAt\":\"2026-12-26T00:00:00Z\"}"));
            Assert.AreEqual("neko", me.DisplayName);
            Assert.AreEqual("pc", me.TokenLabel);
            Assert.AreEqual("2026-12-26T00:00:00Z", me.ExpiresAt);
        }

        [Test]
        public void Capabilities_AcceptsStringOrObjectProjects()
        {
            var caps = GLabHubCapabilities.FromJson(GLabHubJsonReader.ParseObject(
                "{\"methods\":[\"hub.whoami\"],\"notionBoards\":[{\"id\":\"b\",\"name\":\"タスク\"}],\"breviariumProjects\":[\"AC\",{\"id\":\"KS\"}]}"));
            Assert.IsTrue(caps.Supports(GLabHubMethods.HubWhoAmI));
            Assert.AreEqual("タスク", caps.NotionBoards[0].Name);
            CollectionAssert.AreEqual(new[] { "AC", "KS" }, caps.BreviariumProjects);
        }

        [Test]
        public void DiscordMessage_ReadsAttachmentsAndReply()
        {
            var m = GLabHubDiscordMessage.FromJson(GLabHubJsonReader.ParseObject(
                "{\"id\":\"m\",\"authorName\":\"a\",\"content\":\"c\",\"createdAt\":\"t\",\"attachments\":[{\"name\":\"x.png\",\"url\":\"https://cdn.example.test/x.png\"}],\"replyTo\":\"p\"}"));
            Assert.AreEqual("x.png", m.Attachments[0].Name);
            Assert.AreEqual("p", m.ReplyTo);
        }

        [Test]
        public void NotionPage_ReadsItemsAndCursor()
        {
            var page = GLabHubNotionPage.FromJson(GLabHubJsonReader.ParseObject(
                "{\"items\":[{\"pageId\":\"p\",\"title\":\"t\",\"status\":\"Doing\",\"assignees\":[\"A\",{\"name\":\"B\"}],\"due\":null,\"url\":\"u\"}],\"nextCursor\":\"n\"}"));
            Assert.AreEqual("Doing", page.Items[0].Status);
            CollectionAssert.AreEqual(new[] { "A", "B" }, page.Items[0].Assignees);
            Assert.IsNull(page.Items[0].Due);
            Assert.AreEqual("n", page.NextCursor);
        }

        [Test]
        public void Sprint_ReadsRatiosAndGroupsByStatus()
        {
            var s = GLabHubSprintSnapshot.FromJson(GLabHubJsonReader.ParseObject(
                "{\"project\":\"AC\",\"sprint\":{\"name\":\"S1\",\"goal\":\"G\",\"startAt\":\"a\",\"endAt\":\"b\",\"elapsedRatio\":0.6,\"completedRatio\":0.4}," +
                "\"tasks\":[{\"id\":\"1\",\"status\":\"todo\"},{\"id\":\"2\",\"status\":\"done\"},{\"id\":\"3\",\"status\":\"todo\"}],\"updatedAt\":\"u\"}"));

            Assert.AreEqual("G", s.Sprint.Goal);
            Assert.AreEqual(0.2, s.Sprint.Lag, 1e-9);
            var groups = s.TasksByStatus();
            Assert.AreEqual("todo", groups[0].Key);
            Assert.AreEqual(2, groups[0].Value.Count);
            Assert.AreEqual("done", groups[1].Key);
        }

        [Test]
        public void Sprint_NoActiveSprintIsNull()
        {
            var s = GLabHubSprintSnapshot.FromJson(GLabHubJsonReader.ParseObject("{\"project\":\"AC\",\"sprint\":null,\"tasks\":[]}"));
            Assert.IsNull(s.Sprint);
        }

        [Test]
        public void Calliope_MissingDraftFlagIsTreatedAsDraft()
        {
            var p = GLabHubCalliopeProduct.FromJson(GLabHubJsonReader.ParseObject(
                "{\"project\":\"AC\",\"summary\":\"s\",\"domains\":[{\"name\":\"Battle\",\"role\":\"core\",\"relations\":[\"Item\",{\"target\":\"Save\"}]}]}"));
            Assert.IsTrue(p.Draft);
            CollectionAssert.AreEqual(new[] { "Item", "Save" }, p.Domains[0].Relations);
        }

        [Test]
        public void SpecDocument_FallsBackToPayloadWhenBodyKeyUnknown()
        {
            var withBody = GLabHubSpecDocument.FromJson(GLabHubJsonReader.ParseObject("{\"id\":\"1\",\"markdown\":\"# t\"}"));
            Assert.AreEqual("# t", withBody.Body);

            var without = GLabHubSpecDocument.FromJson(GLabHubJsonReader.ParseObject("{\"id\":\"1\",\"other\":\"x\"}"));
            StringAssert.Contains("\"other\"", without.Body);
        }
    }
}
