using Foundation.GLabHub;
using UnityEditor;

namespace Foundation.GLabHubEditor
{
    /// <summary>
    /// Lets runtime code in the Editor (e.g. Melpomene's GLab-UnityHub target in Play Mode) use the
    /// token saved in the GLab Hub window, without the runtime assembly depending on the Editor.
    /// </summary>
    [InitializeOnLoad]
    static class GLabHubEditorCredentialBridge
    {
        static GLabHubEditorCredentialBridge()
        {
            GLabHubCredentials.TokenProvider = () => GLabHubEditorPrefs.Token;
            GLabHubCredentials.UrlProvider = () => GLabHubEditorPrefs.ResolveWebSocketUrl(out _)?.AbsoluteUri;
        }
    }
}
