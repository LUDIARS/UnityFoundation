using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Foundation.GLabHubEditor
{
    sealed class GLabHubPraeformaLinks
    {
        const string PraeformaMenu = "Window/LUDIARS/Praeforma";
        const string OverlayMenu = "Window/LUDIARS/Praeforma GameView Overlay";
        // The Tela window owns this preference and provides the path editor.
        const string NativeExecutablePref = "Praeforma.Tela.Executable";
        const string NativeExecutableName = "praeforma_overlay.exe";
        string _menuError;

        public void OnGUI()
        {
            var packages = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
            var isWindowsEditor = Application.platform == RuntimePlatform.WindowsEditor;
            var status = GLabHubPraeformaAvailability.Evaluate(
                Array.Exists(packages, package => package.name == "jp.ludiars.praeforma"),
                Array.Exists(packages, package => package.name == "jp.ludiars.praeforma.tela"),
                isWindowsEditor,
                isWindowsEditor && HasNativeHost());

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(!GLabHubPraeformaAvailability.CanOpenPraeforma(status)))
                {
                    if (GUILayout.Button("Praeforma を開く（断片登録）")) Open(PraeformaMenu);
                }
                using (new EditorGUI.DisabledScope(!GLabHubPraeformaAvailability.CanOpenOverlaySettings(status)))
                {
                    if (GUILayout.Button("GameView オーバーレイ設定")) Open(OverlayMenu);
                }
            }

            switch (status)
            {
                case GLabHubPraeformaStatus.PraeformaMissing:
                    EditorGUILayout.HelpBox("Praeforma パッケージが未導入です。導入手順を確認してください。", MessageType.Warning);
                    break;
                case GLabHubPraeformaStatus.TelaPackageMissing:
                    EditorGUILayout.HelpBox("GameView オーバーレイには Praeforma Tela パッケージが必要です。", MessageType.Error);
                    break;
                case GLabHubPraeformaStatus.UnsupportedPlatform:
                    EditorGUILayout.HelpBox("GameView オーバーレイは Windows エディターで利用できます。", MessageType.Info);
                    break;
                case GLabHubPraeformaStatus.NativeHostMissing:
                    EditorGUILayout.HelpBox("GameView オーバーレイ用の praeforma_overlay.exe が未設定か見つかりません。オーバーレイ設定で絶対パスを指定してください。", MessageType.Error);
                    break;
            }
            if (_menuError != null) EditorGUILayout.HelpBox(_menuError, MessageType.Error);
        }

        static bool HasNativeHost()
        {
            var path = EditorPrefs.GetString(NativeExecutablePref, string.Empty);
            return Path.IsPathRooted(path) &&
                string.Equals(Path.GetFileName(path), NativeExecutableName, StringComparison.OrdinalIgnoreCase) &&
                File.Exists(path);
        }

        void Open(string menu)
        {
            _menuError = EditorApplication.ExecuteMenuItem(menu)
                ? null
                : $"メニュー「{menu}」を開けません。Package Manager と Console を確認してください。";
        }
    }
}
