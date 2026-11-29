using Foundation.Melpomene;
using Foundation.Tests.Editor.GLabHub;
using NUnit.Framework;

namespace Foundation.Tests.Editor
{
    public class MelpomeneLogRedactorTests
    {
        [Test]
        public void Redact_MasksGLabHubTokens()
        {
            var token = GLabHubTestTokens.NewToken();
            var result = MelpomeneLogRedactor.Redact($"auth with {token} ok");

            StringAssert.DoesNotContain(token, result);
            Assert.AreEqual($"auth with {MelpomeneLogRedactor.TokenMask} ok", result);
        }

        [Test]
        public void Redact_MasksEmailAddresses()
        {
            var result = MelpomeneLogRedactor.Redact("contact someone.name+tag@example.co.jp now");
            Assert.AreEqual($"contact {MelpomeneLogRedactor.EmailMask} now", result);
        }

        [TestCase(@"C:\Users\taro\AppData\Local\Unity\Editor\Editor.log", @"C:\Users\[USER]\AppData\Local\Unity\Editor\Editor.log")]
        [TestCase("D:/Users/山田/project/a.cs", "D:/Users/[USER]/project/a.cs")]
        [TestCase(@"at c:\users\Some One\x.cs:10", @"at c:\users\[USER]\x.cs:10")]
        public void Redact_MasksWindowsUserNameInPaths(string input, string expected)
        {
            Assert.AreEqual(expected, MelpomeneLogRedactor.Redact(input));
        }

        [Test]
        public void Redact_LeavesOrdinaryTextAlone()
        {
            const string text = "Loaded scene Title in 12ms (Assets/Scenes/Title.unity)";
            Assert.AreEqual(text, MelpomeneLogRedactor.Redact(text));
        }

        [Test]
        public void Redact_HandlesNullAndEmpty()
        {
            Assert.IsNull(MelpomeneLogRedactor.Redact(null));
            Assert.AreEqual(string.Empty, MelpomeneLogRedactor.Redact(string.Empty));
        }
    }
}
