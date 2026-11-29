using Foundation.Melpomene;
using NUnit.Framework;

namespace Foundation.Tests.Editor
{
    public class MelpomeneLogBufferTests
    {
        [Test]
        public void Defaults_MatchSpec()
        {
            var buffer = new MelpomeneLogBuffer();
            Assert.AreEqual(2000, buffer.MaxLines);
            Assert.AreEqual(2 * 1024 * 1024, buffer.MaxBytes);
        }

        [Test]
        public void Append_DropsOldestBeyondLineLimit()
        {
            var buffer = new MelpomeneLogBuffer(maxLines: 3);
            for (var i = 1; i <= 5; i++) buffer.Append("line" + i);

            Assert.AreEqual(3, buffer.Count);
            Assert.AreEqual("line3\nline4\nline5\n", buffer.Snapshot());
        }

        [Test]
        public void Append_DropsOldestBeyondByteLimit()
        {
            // Each 9-char line costs (9 + 1) * 2 = 20 bytes; 50 bytes keeps two lines.
            var buffer = new MelpomeneLogBuffer(maxLines: 100, maxBytes: 50);
            buffer.Append("aaaaaaaaa");
            buffer.Append("bbbbbbbbb");
            buffer.Append("ccccccccc");

            Assert.AreEqual(2, buffer.Count);
            Assert.LessOrEqual(buffer.Bytes, 50);
            Assert.AreEqual("bbbbbbbbb\nccccccccc\n", buffer.Snapshot());
        }

        [Test]
        public void Append_TruncatesSingleOversizedLine()
        {
            var buffer = new MelpomeneLogBuffer(maxLines: 10, maxBytes: 20);
            buffer.Append(new string('x', 100));

            Assert.AreEqual(1, buffer.Count);
            Assert.LessOrEqual(buffer.Bytes, 20);
        }

        [Test]
        public void Clear_EmptiesBuffer()
        {
            var buffer = new MelpomeneLogBuffer();
            buffer.Append("x");
            buffer.Clear();
            Assert.AreEqual(0, buffer.Count);
            Assert.AreEqual(0, buffer.Bytes);
        }
    }
}
