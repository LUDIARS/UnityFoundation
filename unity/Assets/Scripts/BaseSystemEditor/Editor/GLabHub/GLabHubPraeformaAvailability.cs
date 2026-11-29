namespace Foundation.GLabHubEditor
{
    public static class GLabHubPraeformaAvailability
    {
        public static GLabHubPraeformaStatus Evaluate(
            bool hasPraeforma, bool hasTela, bool isWindowsEditor, bool hasNativeHost)
        {
            if (!hasPraeforma) return GLabHubPraeformaStatus.PraeformaMissing;
            if (!hasTela) return GLabHubPraeformaStatus.TelaPackageMissing;
            if (!isWindowsEditor) return GLabHubPraeformaStatus.UnsupportedPlatform;
            return hasNativeHost ? GLabHubPraeformaStatus.Ready : GLabHubPraeformaStatus.NativeHostMissing;
        }

        public static bool CanOpenPraeforma(GLabHubPraeformaStatus status)
        {
            return status != GLabHubPraeformaStatus.PraeformaMissing;
        }

        public static bool CanOpenOverlaySettings(GLabHubPraeformaStatus status)
        {
            return status == GLabHubPraeformaStatus.Ready || status == GLabHubPraeformaStatus.NativeHostMissing;
        }
    }
}
