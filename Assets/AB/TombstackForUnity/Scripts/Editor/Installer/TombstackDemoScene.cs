using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AnkleBreaker.TombstackForUnity.Installer.Editor
{
    /// <summary>
    /// Finds and opens the demo scene — the scene whose single GameObject fires every signal the SDK
    /// captures from its Inspector, and this package's answer to "prove it works" without asking the
    /// buyer to write a script first.
    ///
    /// <para>Lives in the installer assembly, which references nothing and always compiles, so the
    /// CLICKME hub and the menus can reach it — and so it can still explain why the
    /// scene is unopenable in the one state that matters: the SDK missing, which leaves the demo's
    /// own assembly uncompiled and every component in that scene a missing script.</para>
    /// </summary>
    public static class TombstackDemoScene
    {
        private const string LOG_PREFIX = "[Tombstack For Unity] ";

        /// <summary>Asset name of the scene, without extension.</summary>
        public const string SceneName = "TombstackDemo";

        /// <summary>
        /// Assembly holding the demo component. It is define-constrained on the SDK being installed,
        /// so its absence is exactly the case where opening the scene would show broken components.
        /// </summary>
        public const string AssemblyName = "AnkleBreaker.TombstackForUnity.Examples";

        private const string COMPONENT_TYPE = "AnkleBreaker.TombstackForUnity.Examples.TombstackDemo";

        /// <summary>The scene exists in this project.</summary>
        public static bool Exists => FindPath() != null;

        /// <summary>
        /// The scene exists and its component compiles. False while Unity is still building the
        /// assembly after an install, which is why callers disable rather than hide their button.
        /// </summary>
        public static bool IsAvailable => Exists && TombstackPlugin.IsAssemblyLoaded(AssemblyName);

        /// <summary>Project path of the demo scene, or null when it is not in this project.</summary>
        public static string FindPath()
        {
            string fallback = null;
            foreach (var guid in AssetDatabase.FindAssets(SceneName + " t:Scene"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path)) continue;

                // An Asset Store import lands wherever the buyer drops it, so the package folder is
                // a preference and not a requirement.
                if (path.Contains("TombstackForUnity")) return path;
                fallback ??= path;
            }
            return fallback;
        }

        /// <summary>
        /// Opens the demo scene and selects the GameObject carrying the demo component, so the panel
        /// of buttons is on screen the moment the scene loads.
        /// </summary>
        /// <returns>False when the scene could not be opened; the reason is logged.</returns>
        public static bool Open()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning(LOG_PREFIX + "Exit Play Mode before opening the demo scene.");
                return false;
            }

            string path = FindPath();
            if (path == null)
            {
                Debug.LogWarning(LOG_PREFIX + "The demo scene (" + SceneName + ".unity) is not in " +
                                 "this project. It ships under Examples/Scenes.");
                return false;
            }

            if (!TombstackPlugin.IsAssemblyLoaded(AssemblyName))
            {
                Debug.LogWarning(LOG_PREFIX + "The demo scene needs the Tombstack SDK: its component " +
                                 "only compiles once the SDK is installed, and without it the scene " +
                                 "opens with a missing script. Install the SDK from CLICKME or " +
                                 "Tools > AnkleBreaker > Tombstack For Unity > Install or Update SDK, " +
                                 "or wait for Unity to finish compiling.");
                return false;
            }

            // Cancelling the save prompt means cancelling the whole thing — silently discarding the
            // user's open scene to show them a demo would be an unforgivable trade.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogWarning(LOG_PREFIX + "Could not open " + path + ".");
                return false;
            }

            SelectDemoObject();
            return true;
        }

        /// <summary>
        /// Selects the demo GameObject by the type name of its component rather than by object name,
        /// so renaming the GameObject in the scene cannot quietly break this.
        /// </summary>
        private static void SelectDemoObject()
        {
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (var component in root.GetComponentsInChildren<Component>(true))
                {
                    // Null entries are missing scripts, which is precisely what the assembly check
                    // above exists to prevent — but a scene edited by hand can still carry one.
                    if (component == null) continue;
                    if (component.GetType().FullName != COMPONENT_TYPE) continue;

                    Selection.activeGameObject = component.gameObject;
                    EditorGUIUtility.PingObject(component.gameObject);
                    return;
                }
            }
        }
    }
}
