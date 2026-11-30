using System.Reflection;
using Foundation.PlayMode;
using NUnit.Framework;
using UnityEngine;

namespace Foundation.Tests.Editor
{
    public class SingletonPlayModeTests
    {
        [SetUp]
        public void SetUp() => FoundationPlayModeReset.Reset();

        [TearDown]
        public void TearDown() => FoundationPlayModeReset.Reset();

        [Test]
        public void ManagedInstanceIsRenewedOnEachReset()
        {
            var first = PlayModeSingleton<object>.GetOrCreate(() => new object());
            for (var playback = 0; playback < 2; playback++)
            {
                Assert.That(PlayModeSingleton<object>.GetOrCreate(() => new object()), Is.SameAs(first));
                FoundationPlayModeReset.Reset();

                var next = PlayModeSingleton<object>.GetOrCreate(() => new object());
                Assert.That(next, Is.Not.SameAs(first));
                first = next;
            }
        }

        [Test]
        public void ExistingComponentReinitializesWhenItRegistersInTheNextSession()
        {
            var owner = new GameObject("Singleton owner");
            try
            {
                var component = owner.AddComponent<PlayModeTestBehaviour>();
                component.InvokeAwake();
                component.Value = 42;
                Assert.That(PlayModeTestBehaviour.Instance, Is.SameAs(component));

                FoundationPlayModeReset.Reset();
                Assert.That(PlayModeTestBehaviour.Instance, Is.Null);
                component.InvokeOnEnable();

                Assert.That(PlayModeTestBehaviour.Instance, Is.SameAs(component));
                Assert.That(component.Value, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void DuplicateComponentIsDestroyed()
        {
            var owner = new GameObject("Singleton owner");
            var duplicateOwner = new GameObject("Duplicate owner");
            try
            {
                var first = owner.AddComponent<PlayModeTestBehaviour>();
                first.InvokeAwake();
                var duplicate = duplicateOwner.AddComponent<PlayModeTestBehaviour>();
                if (duplicate != null)
                    duplicate.InvokeAwake();

                Assert.That(duplicate == null, Is.True);
                Assert.That(PlayModeTestBehaviour.Instance, Is.SameAs(first));
                Assert.That(duplicateOwner != null, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(duplicateOwner);
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void QuittingPreventsInstanceCreation()
        {
            var owner = new GameObject("Singleton owner");
            try
            {
                var component = owner.AddComponent<PlayModeTestBehaviour>();
                component.InvokeAwake();
                Assert.That(PlayModeTestBehaviour.Instance, Is.SameAs(component));

                typeof(SingletonApplicationLifetime).GetMethod(
                    "MarkQuitting", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
                Assert.That(PlayModeTestBehaviour.Instance, Is.Null);

                Object.DestroyImmediate(owner);
                Assert.That(PlayModeTestBehaviour.Instance, Is.Null);
                Assert.That(Object.FindAnyObjectByType<PlayModeTestBehaviour>(), Is.Null);
            }
            finally
            {
                if (owner != null)
                    Object.DestroyImmediate(owner);
            }
        }
    }
}
