using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AnkleBreaker.TombstackForUnity.Installer.Editor.Hub
{
    /// <summary>
    /// Deletes what an earlier version of this package left behind. A package import adds and
    /// overwrites, it never deletes: a buyer who updates keeps every file the old version shipped
    /// and this one no longer does, an old Welcome window and its duplicate menu included.
    ///
    /// <para>The list is written by <c>welcome.py stamp</c> from the config's <c>legacy</c> block.
    /// Each entry is resolved by GUID, so a package folder the buyer moved is still found. It is
    /// deleted only when it lies under Assets/, its file name is the recorded one (a GUID reused
    /// by something else is left alone) and it is not part of this window. A listed folder goes
    /// only once it is empty. Once nothing is left, a load costs one GUID lookup per entry.</para>
    ///
    /// <para>Stamped only for a package that has a legacy or rehome list, into the Welcome's own assembly:
    /// it depends on nothing but the editor.</para>
    /// </summary>
    [InitializeOnLoad]
    internal static class TombstackForUnityHubLegacy
    {
        private const string SELF = "TombstackForUnityHubLegacy";

        /// <summary>GUID, then the asset path in the version that shipped it. Files first, then
        /// folders deepest first.</summary>
        private static readonly string[] ENTRIES =
        {
            "5aa05420ef13f404d92bd407cb881e4b", "Assets/AB/TombstackForUnity/Scripts/Editor/Welcome/TombstackWelcome.uss",
            "d7823bbbcf3f6eb4eb17e286d1cbd0e1", "Assets/AB/TombstackForUnity/Scripts/Editor/Welcome/TombstackWelcome.uxml",
            "03a7c4a8be0bf3f448a58bac04562dee", "Assets/AB/TombstackForUnity/Scripts/Editor/Welcome/TombstackWelcomeWindow.cs",
            "593b06bd0b61c55488be64e8c17e1f83", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/TombstackForUnitySetupSO.cs",
            "e9dd798b2dd0b9e4f92ae2ca4a7d9ca3", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Cards/Cartograph.jpg",
            "aa06eab098d79a848a51adc47fbe7209", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Cards/Changeling.jpg",
            "1abb03e6c704dfc4e9b723cceae02b90", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Cards/CinematicCameraController.jpg",
            "c25bc4b5341224147b3d003955398ee7", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Cards/Engraver.jpg",
            "02b3126495f51ac43a777e4a4e0e7e13", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Cards/EnvironmentRocks.jpg",
            "83fafdc19abe7524a87f907bc1b6ee75", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Cards/Gatling.jpg",
            "5ea3ac1985e581148890d8f2a3a99da9", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Cards/ManagersLoader.jpg",
            "4363e822923c8164cb506d15d8ed133a", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Cards/ManagersLoaderFishNet.jpg",
            "196475adb809c4e4580f9328aef0e7fe", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Cards/MapGUIPro.jpg",
            "462891e6cdd25eb40b6d431fb7f08a91", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Cards/MCPForUnity.jpg",
            "1fa74c25fc0e7e744aa9313c0fd494ab", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Cards/PopupMaster.jpg",
            "2e15babf31a2d4f448bdeebf9fd39665", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Cards/RadialMenu.jpg",
            "cfc3b37837a23cf45a16c5109091dd15", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Cards/Tombstack.jpg",
            "8029b83cb8b622d4ea1b2bde161d6831", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Cards/TweenInInspector.jpg",
            "1a8468e3dc0ce4a42bcdb7d53c17cbc3", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Games/kickdom-hero.jpg",
            "f34c5bedc2fba92469723d0b0af4c898", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Games/kickdom-logo.png",
            "d4d339a7e96a9a4418e34b5056ded53b", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Games/mithrall-hero.jpg",
            "5bf858ad67feeed49acbc5c9d59f5791", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Games/mithrall-logo.png",
            "509781f3f00928840a8eb3b9ba211535", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Icon.png",
            "2c72627ed7be63c41b87c562d3b5e7a8", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Tombstack.clickme.json",
            "3e61e4aeabbdbde42804361eadb81f00", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Tombstack.welcome.json",
            "d572a9a69656aac8461a47ca13b5c828", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/TombstackClickMe.cs",
            "8cc7d8b0ac9b6524b8766abbc9321910", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/TombstackClickMe.uss",
            "54cd3498f1126db4bafd6a4f44bf2e7f", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/TombstackWelcome.ClickMe.cs",
            "477014d78909517498b027d9866b09e6", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/TombstackWelcome.cs",
            "c344fd768518f514990fe2f447c4fd3b", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/TombstackWelcome.Start.cs",
            "45fe25a560a047743baaed3bc89107c2", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/TombstackWelcome.Store.cs",
            "189d96d35014b6649970b4adba12471c", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/TombstackWelcome.uss",
            "a030734eed72f164c995bf453fdd5cdc", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/TombstackWelcomeLegacy.cs",
            "8bcedb8336539564ea3cdf0ea1acbf20", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/TombstackWelcomeModel.cs",
            "e2961e92f1e0cd748b6b8330d649f265", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/TombstackWelcomeServices.cs",
            "d290ca4002f339b4db446cbbfbf98289", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/welcome-catalog.json",
            "3bc5f61aa41f55c4382bc1d131a8a0f1", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Cards",
            "82c0280a60794b64092ee195158e4c44", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media/Games",
            "75f6c230738ece541b899a7ea2a22e95", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome/Media",
            "266efb6674f6a064090a0afb2c55bec2", "Assets/AB/TombstackForUnity/Scripts/Editor/Installer/Welcome",
            "ba3f47a572da3ec4eb7fd93857e684a7", "Assets/AB/TombstackForUnity/Scripts/Editor/Welcome",
        };

        /// <summary>What the stamp writes beside this file: never deleted, whatever the list says.</summary>
        private static readonly string[] OWN = { "TombstackForUnityHub.cs", "TombstackForUnityHubInspector.cs", "TombstackForUnityHubLegacy.cs" };

        /// <summary>GUID, then file name: files this version ships directly in the package root.
        /// An update onto a root folder with another name (renamed by the buyer or by an earlier
        /// version) places a new root-level file in a fresh folder named after ours; a folder that
        /// holds nothing but such files is moved home and removed.</summary>
        private static readonly string[] REHOME = {  };

        /// <summary>Folders between the package root and this file.</summary>
        private const int ROOT_DEPTH = 4;

        /// <summary>EditorApplication.update, not delayCall: an editor left in the background after
        /// an import keeps its delayCall queue pending for minutes, while update keeps ticking.</summary>
        static TombstackForUnityHubLegacy()
        {
            EditorApplication.update -= WaitForIdle;
            EditorApplication.update += WaitForIdle;
        }

        /// <summary>No asset is deleted while the editor imports, compiles, plays or builds.</summary>
        private static void WaitForIdle()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
                return;
            EditorApplication.update -= WaitForIdle;
            Run();
        }

        /// <summary>Deletes what remains of the list and returns the removed asset paths.</summary>
        internal static List<string> Run()
        {
            var removed = new List<string>();
            string own = OwnFolder();
            if (own == null) return removed;
            Rehome(own);

            var files = new List<string>();
            var folders = new List<string>();
            for (int i = 0; i + 1 < ENTRIES.Length; i += 2)
            {
                string path = AssetDatabase.GUIDToAssetPath(ENTRIES[i]);
                if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.Ordinal)) continue;
                if (!string.Equals(Path.GetFileName(path), Path.GetFileName(ENTRIES[i + 1]), StringComparison.Ordinal)) continue;
                if (IsOwn(path, own)) continue;
                if (AssetDatabase.IsValidFolder(path)) folders.Add(path);
                else if (File.Exists(path)) files.Add(path);
            }
            if (files.Count == 0 && folders.Count == 0) return removed;

            if (files.Count > 0)
            {
                CloseWindowsOf(files);
                var failed = new List<string>();
                AssetDatabase.DeleteAssets(files.ToArray(), failed);
                foreach (string file in files)
                    if (!failed.Contains(file)) removed.Add(file);
            }

            folders.Sort((a, b) => b.Length.CompareTo(a.Length));
            foreach (string folder in folders)
            {
                if (Directory.Exists(folder) && Directory.GetFileSystemEntries(folder).Length == 0 && AssetDatabase.DeleteAsset(folder))
                    removed.Add(folder);
            }

            if (removed.Count > 0)
                Debug.Log("Tombstack For Unity: removed " + removed.Count + " asset(s) left by its previous version " +
                          "(a package import never deletes):\n" + string.Join("\n", removed));
            return removed;
        }

        /// <summary>Moves stray root-level files into the package root. Only a folder holding
        /// nothing but these files counts as stray: one the buyer filled is left alone.</summary>
        private static void Rehome(string own)
        {
            if (REHOME.Length == 0) return;
            string root = own;
            for (int i = 0; i < ROOT_DEPTH && !string.IsNullOrEmpty(root); i++)
                root = Path.GetDirectoryName(root)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(root) || !AssetDatabase.IsValidFolder(root)) return;

            var moved = new List<string>();
            var strays = new HashSet<string>();
            for (int i = 0; i + 1 < REHOME.Length; i += 2)
            {
                string path = AssetDatabase.GUIDToAssetPath(REHOME[i]);
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) continue;
                string dir = Path.GetDirectoryName(path)?.Replace('\\', '/');
                if (dir == root || !HoldsOnlyRootFiles(dir)) continue;
                string target = root + "/" + REHOME[i + 1];
                if (File.Exists(target) || !string.IsNullOrEmpty(AssetDatabase.MoveAsset(path, target))) continue;
                moved.Add(path + " -> " + target);
                strays.Add(dir);
            }
            foreach (string dir in strays)
                if (Directory.Exists(dir) && Directory.GetFileSystemEntries(dir).Length == 0) AssetDatabase.DeleteAsset(dir);

            if (moved.Count > 0)
                Debug.Log("Tombstack For Unity: moved " + moved.Count + " file(s) into the package folder " +
                          "(an update onto a renamed folder placed them beside it):\n" + string.Join("\n", moved));
        }

        private static bool HoldsOnlyRootFiles(string dir)
        {
            if (string.IsNullOrEmpty(dir) || Directory.GetDirectories(dir).Length > 0) return false;
            foreach (string file in Directory.GetFiles(dir))
            {
                string name = Path.GetFileName(file);
                if (name.EndsWith(".meta", StringComparison.Ordinal)) name = name.Substring(0, name.Length - 5);
                bool known = false;
                for (int i = 1; i < REHOME.Length; i += 2) known |= REHOME[i] == name;
                if (!known) return false;
            }
            return true;
        }

        /// <summary>An old window already open would outlive its script by one domain reload.</summary>
        private static void CloseWindowsOf(List<string> files)
        {
            var doomed = new HashSet<string>(files);
            foreach (EditorWindow window in Resources.FindObjectsOfTypeAll<EditorWindow>())
            {
                MonoScript script = window != null ? MonoScript.FromScriptableObject(window) : null;
                if (script != null && doomed.Contains(AssetDatabase.GetAssetPath(script))) window.Close();
            }
        }

        private static string OwnFolder()
        {
            foreach (string guid in AssetDatabase.FindAssets(SELF + " t:MonoScript"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileName(path) == SELF + ".cs") return Path.GetDirectoryName(path)?.Replace('\\', '/');
            }
            return null;
        }

        /// <summary>This window's files, its Media, its folder and every folder holding it.</summary>
        private static bool IsOwn(string path, string own)
        {
            if (path == own || own.StartsWith(path + "/", StringComparison.Ordinal)) return true;
            if (path.StartsWith(own + "/Media/", StringComparison.Ordinal)) return true;
            string dir = Path.GetDirectoryName(path)?.Replace('\\', '/');
            return dir == own && Array.IndexOf(OWN, Path.GetFileName(path)) >= 0;
        }
    }
}
