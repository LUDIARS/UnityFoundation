using System;
using System.Linq;
using System.Reflection;
using Foundation.PlayMode.Editor;
using Foundation.PlayMode;
using NUnit.Framework;

namespace Foundation.Tests.Editor
{
    public class PlayModeStaticAuditTests
    {
        private static class Uncovered
        {
            public static int Counter;
            public const int Constant = 1;
            public static readonly int ReadOnly = 2;

            [PlayModeResetIgnore("テスト用の除外")]
            public static int Kept;

            public static string Text { get; set; }
            public static void InvalidReset(int parameter) => Counter = parameter;
        }

        private static class Covered
        {
            public static int Counter;

            public static int Forgotten;
            public static string Text { get; set; }

            [PlayModeReset(nameof(Counter), nameof(Text))]
            public static void Clear()
            {
                Counter = 0;
                Text = null;
            }
        }

        [Test]
        public void AuditFindsOnlyUncoveredMutableFields()
        {
            var types = new[] { typeof(Uncovered), typeof(Covered) };
            var methods = new[]
            {
                typeof(Uncovered).GetMethod(nameof(Uncovered.InvalidReset)),
                typeof(Covered).GetMethod(nameof(Covered.Clear))
            };

            var fields = PlayModeStaticAudit.FindUncoveredFields(types, methods).ToArray();

            Assert.That(fields.Count(field => field.DeclaringType == typeof(Uncovered)), Is.EqualTo(2));
            Assert.That(fields.Select(field => field.Name), Is.EquivalentTo(
                new[] { nameof(Uncovered.Counter), "<Text>k__BackingField", nameof(Covered.Forgotten) }));
        }

        [Test]
        public void AttributedMethodIsDiscoveredAndInvoked()
        {
            Covered.Counter = 42;
            FoundationPlayModeReset.Reset();

            Assert.That(Covered.Counter, Is.Zero);
        }
    }
}
