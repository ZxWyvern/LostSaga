using AnkleBreaker.TombstackForUnity.Installer.Editor;
using UnityEditor;
using UnityEngine;

namespace AnkleBreaker.TombstackForUnity.Editor.Docs
{
    /// <summary>
    /// Resolves the clickable-link schemes used across the Documentation window. Every inline
    /// <c>&lt;link="scheme:arg"&gt;</c> in a paragraph and every action button routes through
    /// <see cref="Handle"/>:
    /// <list type="bullet">
    /// <item><c>page:{id}</c> — navigate to another doc page.</item>
    /// <item><c>menu:{path}</c> — execute an editor menu item.</item>
    /// <item><c>asset:{path}</c> — ping + select a project asset.</item>
    /// <item><c>url:{https…}</c> — open an external URL.</item>
    /// <item><c>copy:{text}</c> — put a snippet on the clipboard.</item>
    /// <item><c>action:{name}</c> — run one of this package's own operations.</item>
    /// </list>
    /// </summary>
    internal static class DocActions
    {
        private const string LOG_PREFIX = "[Tombstack For Unity Docs] ";

        public static void Handle(string link)
        {
            if (string.IsNullOrEmpty(link)) return;
            int separator = link.IndexOf(':');
            if (separator < 0)
            {
                Debug.LogWarning(LOG_PREFIX + "Unrecognized link '" + link + "'.");
                return;
            }
            string scheme = link.Substring(0, separator);
            string arg = link.Substring(separator + 1);

            switch (scheme)
            {
                case "page":
                    TombstackDocsWindow.OpenPage(arg);
                    break;
                case "menu":
                    if (!EditorApplication.ExecuteMenuItem(arg))
                        Debug.LogWarning(LOG_PREFIX + "Menu item not found: " + arg +
                                         ". Menu items added by the Tombstack SDK only exist once it is installed.");
                    break;
                case "asset":
                    SelectAsset(arg);
                    break;
                case "url":
                    Application.OpenURL(arg);
                    break;
                case "copy":
                    EditorGUIUtility.systemCopyBuffer = arg;
                    Debug.Log(LOG_PREFIX + "Copied to clipboard: " + arg);
                    break;
                case "action":
                    RunAction(arg);
                    break;
                default:
                    Debug.LogWarning(LOG_PREFIX + "Unknown link scheme '" + scheme + "'.");
                    break;
            }
        }

        /// <summary>
        /// Documentation that can perform the thing it describes. Every target here is an operation
        /// this package owns, so a doc page never has to tell the reader to go find a button
        /// somewhere else.
        /// </summary>
        private static void RunAction(string action)
        {
            switch (action)
            {
                case "install-sdk":
                    TombstackPluginInstaller.InstallLatest();
                    break;
                case "check-updates":
                    TombstackUpdateChecker.Check(force: true);
                    break;
                case "open-welcome":
                    // The Welcome ships with the SDK: before the SDK, this opens the SDK setup.
                    if (!TombstackWindows.OpenWelcome()) TombstackDependenciesInstaller.OpenWindow();
                    break;
                case "open-package-manager":
                    TombstackPluginInstaller.OpenInPackageManager();
                    break;
                case "open-demo-scene":
                    TombstackDemoScene.Open();
                    break;
                // Not menu: links — a menu item registered by the SDK is absent from Unity's menu
                // table until the domain reloads after its install. These resolve the window either way.
                case "open-hub":
                    TombstackPlugin.OpenHub();
                    break;
                case "open-signin":
                    TombstackPlugin.OpenSignIn();
                    break;
                case "open-project-settings":
                    TombstackPlugin.OpenProjectSettings();
                    break;
                default:
                    Debug.LogWarning(LOG_PREFIX + "Unknown action '" + action + "'.");
                    break;
            }
        }

        private static void SelectAsset(string path)
        {
            var asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (asset == null)
            {
                Debug.LogWarning(LOG_PREFIX + "Asset not found: " + path);
                return;
            }
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }
    }
}
