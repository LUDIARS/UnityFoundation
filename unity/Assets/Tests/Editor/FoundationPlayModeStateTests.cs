using System;
using System.Reflection;
using DataManagement;
using Foundation.GLabHub;
using Foundation.Melpomene;
using NUnit.Framework;

namespace Foundation.Tests.Editor
{
    public class FoundationPlayModeStateTests
    {
        [Test]
        public void ResetClearsStateBetweenTwoPlaySessions()
        {
            var reset = typeof(MasterData).Assembly.GetType("FoundationPlayModeState", true)
                .GetMethod("Reset", BindingFlags.Static | BindingFlags.NonPublic);
            var tokenProvider = GLabHubCredentials.TokenProvider;
            var urlProvider = GLabHubCredentials.UrlProvider;

            try
            {
                for (var session = 0; session < 2; session++)
                {
                    var master = MasterData.Instance;
                    var bridge = SequenceBridge.Instance;
                    var settings = GameSettings.SceneTypeDic;
                    Assert.That(SequenceBridge.RegisterSequence("play-mode-test", new SequencePackage()), Is.True);
                    settings["play-mode-test"] = new GameSettings.SceneSetting();
                    Func<string> overrideProvider = () => "play-mode-test";
                    GLabHubCredentials.TokenProvider = overrideProvider;
                    GLabHubCredentials.UrlProvider = overrideProvider;

                    reset.Invoke(null, null);

                    Assert.That(MasterData.Instance, Is.Not.SameAs(master));
                    Assert.That(SequenceBridge.Instance, Is.Not.SameAs(bridge));
                    Assert.That(GameSettings.SceneTypeDic, Is.Not.SameAs(settings));
                    Assert.That(GameSettings.SceneTypeDic.ContainsKey("play-mode-test"), Is.False);
                    Assert.That(GLabHubCredentials.TokenProvider, Is.Not.SameAs(overrideProvider));
                    Assert.That(GLabHubCredentials.UrlProvider, Is.Not.SameAs(overrideProvider));
                }
            }
            finally
            {
                reset.Invoke(null, null);
                GLabHubCredentials.TokenProvider = tokenProvider;
                GLabHubCredentials.UrlProvider = urlProvider;
            }
        }

        [Test]
        public void ResetDiscardsPreviousMelpomeneLogBuffer()
        {
            var reset = typeof(MelpomeneRuntimeBootstrap)
                .GetMethod("ResetPlayModeState", BindingFlags.Static | BindingFlags.NonPublic);
            try
            {
                MelpomeneLogCollector.Install();
                var previousBuffer = MelpomeneLogCollector.Buffer;

                reset.Invoke(null, null);

                Assert.That(MelpomeneLogCollector.IsInstalled, Is.False);
                MelpomeneLogCollector.Install();
                Assert.That(MelpomeneLogCollector.Buffer, Is.Not.SameAs(previousBuffer));
            }
            finally
            {
                MelpomeneLogCollector.Uninstall();
            }
        }
    }
}
