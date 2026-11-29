using Foundation.GLabHubEditor;
using NUnit.Framework;

namespace Foundation.Tests.Editor.GLabHub
{
    public class GLabHubPraeformaAvailabilityTests
    {
        [TestCase(false, false, true, false, GLabHubPraeformaStatus.PraeformaMissing, false, false)]
        [TestCase(false, true, true, true, GLabHubPraeformaStatus.PraeformaMissing, false, false)]
        [TestCase(true, false, true, true, GLabHubPraeformaStatus.TelaPackageMissing, true, false)]
        [TestCase(true, true, false, true, GLabHubPraeformaStatus.UnsupportedPlatform, true, false)]
        [TestCase(true, true, true, false, GLabHubPraeformaStatus.NativeHostMissing, true, true)]
        [TestCase(true, true, true, true, GLabHubPraeformaStatus.Ready, true, true)]
        public void AvailabilityDeterminesWhichWindowsCanOpen(
            bool hasPraeforma, bool hasTela, bool isWindowsEditor, bool hasNativeHost,
            GLabHubPraeformaStatus expected, bool canOpenPraeforma, bool canOpenOverlaySettings)
        {
            var status = GLabHubPraeformaAvailability.Evaluate(hasPraeforma, hasTela, isWindowsEditor, hasNativeHost);

            Assert.AreEqual(expected, status);
            Assert.AreEqual(canOpenPraeforma, GLabHubPraeformaAvailability.CanOpenPraeforma(status));
            Assert.AreEqual(canOpenOverlaySettings, GLabHubPraeformaAvailability.CanOpenOverlaySettings(status));
        }
    }
}
