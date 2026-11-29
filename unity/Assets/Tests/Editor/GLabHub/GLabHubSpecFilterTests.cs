using System.Collections.Generic;
using Foundation.GLabHub;
using NUnit.Framework;

namespace Foundation.Tests.Editor.GLabHub
{
    public class GLabHubSpecFilterTests
    {
        static List<GLabHubSpecItem> Items()
        {
            return new List<GLabHubSpecItem>
            {
                new GLabHubSpecItem { Id = "1", Title = "PlayerMover の移動仕様" },
                new GLabHubSpecItem { Id = "2", Title = "インベントリ" },
                new GLabHubSpecItem { Id = "3", Title = "セーブ" },
            };
        }

        [Test]
        public void NoSelection_ReturnsAll()
        {
            Assert.AreEqual(3, GLabHubSpecFilter.RelatedTo(Items(), null).Count);
        }

        [Test]
        public void MatchesClassNameInTitle()
        {
            var result = GLabHubSpecFilter.RelatedTo(Items(), "Assets/Scripts/Player/PlayerMover.cs");
            Assert.AreEqual(1, result.Count);
            Assert.AreEqual("1", result[0].Id);
        }

        [Test]
        public void MatchesPathOrWholeWordInLoadedBody()
        {
            var bodies = new Dictionary<string, string>
            {
                ["2"] = "対象: Assets/Scripts/Items/Inventory.cs",
                ["3"] = "SaveSystem を使う。InventoryView とは無関係",
            };

            var byPath = GLabHubSpecFilter.RelatedTo(Items(), "Assets\\Scripts\\Items\\Inventory.cs", bodies);
            Assert.AreEqual(1, byPath.Count);
            Assert.AreEqual("2", byPath[0].Id);

            // "Inventory" must not match "InventoryView" by substring.
            var byWord = GLabHubSpecFilter.RelatedTo(Items(), "Assets/UI/Inventory.cs", new Dictionary<string, string> { ["3"] = bodies["3"] });
            Assert.AreEqual(0, byWord.Count);
        }
    }
}
