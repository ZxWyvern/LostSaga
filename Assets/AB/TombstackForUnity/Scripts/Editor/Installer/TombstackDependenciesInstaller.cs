using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AnkleBreaker.TombstackForUnity.Installer.Editor
{
    public enum DependencyInstallMethod
    {
        Git,
        AssetStore
    }

    [Serializable]
    public class DependencyInfo
    {
        public string DisplayName;
        // Must match the `name` in the dependency's own package.json — it is the only
        // authority. A guessed id here is what shipped `com.anklebreaker.core` into the
        // User Guide of a sibling package and bricked a buyer's project.
        public string PackageId;
        public string AssemblyName;
        public DependencyInstallMethod InstallMethod;
        public string GitUrl;
        public string AssetStoreUrl;
    }

    /// <summary>
    /// Dependency gate for Tombstack For Unity.
    ///
    /// <para>This package has exactly one dependency and it is also its whole reason to exist: the
    /// Tombstack SDK. So the familiar AnkleBreaker installer contract — detect on domain reload,
    /// offer a one-click install, never claim success on a package that did not compile — is what
    /// drives the product itself, not a side door next to it.</para>
    /// </summary>
    public static class TombstackDependenciesInstaller
    {
        private const string LOG_PREFIX = "[Tombstack For Unity] ";

        // This package ships no runtime code — there is nothing for a player build to contain — so
        // the assembly whose compilation gates "ready" is the editor one. Reporting deps installed
        // while our own windows failed to compile would be the false success this check prevents.
        private const string OWN_ASSEMBLY = "AnkleBreaker.TombstackForUnity.Editor";

        private const string SESSION_KEY_DISMISSED = "AB.TombstackForUnity.DepsDismissed";

        private static readonly DependencyInfo[] Dependencies =
        {
            new DependencyInfo
            {
                DisplayName   = TombstackPlugin.DisplayName + " SDK",
                PackageId     = TombstackPlugin.PackageId,
                AssemblyName  = TombstackPlugin.RuntimeAssemblyName,
                InstallMethod = DependencyInstallMethod.Git,
                GitUrl        = TombstackPlugin.GitUrl
            }
        };

        // -- Auto-check on domain reload -------------------------------------

        // The Welcome ships with the SDK, so while the SDK is missing nothing but this check can
        // tell the buyer what to do: it opens the SDK setup, once per session.
        //
        // Startup sequencing, learned the hard way. Unity applies the saved window layout while the
        // editor boots, and applying a layout closes every window open at that moment — a prompt
        // opened from a plain delayCall lands on the wrong side of it and vanishes without a trace.
        // The check waits for the editor to fall quiet, then confirms its window survived and opens
        // once more if it did not.
        private const double SETTLE_SECONDS = 1.0;
        private const int MAX_OPEN_ATTEMPTS = 2;

        private static double _quietSince = -1.0;
        private static int _openAttempts;

        // True between "this check opened the SDK setup" and "this check saw it survive": a close in
        // that gap is the layout, not a person, so it is not taken as a dismissal.
        private static bool _awaitingOpenConfirmation;

        [InitializeOnLoadMethod]
        private static void CheckOnLoad()
        {
            // Headless imports (CI, Asset Store validation, cloud builds) must never pop a window —
            // it can stall a -batchmode -quit process indefinitely.
            if (Application.isBatchMode) return;

            _quietSince = -1.0;
            _openAttempts = 0;
            _awaitingOpenConfirmation = false;
            EditorApplication.update += RunStartupCheck;
        }

        private static void RunStartupCheck()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                _quietSince = -1.0;
                return;
            }

            if (_quietSince < 0.0)
            {
                _quietSince = EditorApplication.timeSinceStartup;
                return;
            }
            if (EditorApplication.timeSinceStartup - _quietSince < SETTLE_SECONDS) return;

            if (TombstackPlugin.IsInstalled)
            {
                Done();
                // Reaching here after a removal should prompt again, so the dismiss is per-session.
                SessionState.SetBool(SESSION_KEY_DISMISSED, false);
                NotifyIfOutdated();
                return;
            }

            if (EditorWindow.HasOpenInstances<TombstackDependencyWindow>())
            {
                _awaitingOpenConfirmation = false;
                Done();
                return;
            }

            if (SessionState.GetBool(SESSION_KEY_DISMISSED, false) || !TombstackPrefs.AutoOpenWhenMissing ||
                _openAttempts >= MAX_OPEN_ATTEMPTS)
            {
                Done();
                return;
            }

            // A window brings the editor to the front: an editor started in the background (by an
            // agent, a script) keeps waiting until the user comes back to it.
            if (!UnityEditorInternal.InternalEditorUtility.isApplicationActive) return;

            _openAttempts++;
            // Re-arm the settle window so the next pass verifies this open survived rather than
            // stacking a second one on top of it.
            _quietSince = EditorApplication.timeSinceStartup;
            _awaitingOpenConfirmation = true;
            OpenWindow();
        }

        /// <summary>The SDK setup closed while the SDK is still missing: a person closing it has
        /// answered for this session, so recompiles do not bring it back.</summary>
        internal static void NotifySetupClosed()
        {
            if (_awaitingOpenConfirmation || TombstackPlugin.IsInstalled) return;
            SetDismissed();
        }

        private static void Done() => EditorApplication.update -= RunStartupCheck;

        /// <summary>
        /// Reports a newer SDK version once — never twice for the same version, never as a window
        /// that steals focus while someone is working.
        /// </summary>
        private static void NotifyIfOutdated()
        {
            if (!TombstackPrefs.NotifyUpdates) return;

            TombstackUpdateChecker.Check(force: false, callback: result =>
            {
                if (result.Status != TombstackUpdateStatus.UpdateAvailable) return;
                if (TombstackPrefs.LastNotifiedVersion == result.LatestVersion) return;

                TombstackPrefs.LastNotifiedVersion = result.LatestVersion;
                Debug.Log(LOG_PREFIX + TombstackPlugin.DisplayName + " v" + result.LatestVersion +
                          " is available (installed: v" + result.InstalledVersion +
                          "). Use Tools > AnkleBreaker > Tombstack For Unity > Install or Update SDK.");
            });
        }

        public static void SetDismissed() => SessionState.SetBool(SESSION_KEY_DISMISSED, true);

        // -- Detection -------------------------------------------------------

        /// <summary>Every dependency present <b>and</b> this package's own editor assembly compiled.</summary>
        public static bool AllDependenciesInstalled()
            => AllRequiredDepsInstalled() && IsOwnAssemblyLoaded();

        public static bool AllRequiredDepsInstalled()
        {
            foreach (var dep in Dependencies)
                if (!TombstackPlugin.IsAssemblyLoaded(dep.AssemblyName)) return false;
            return true;
        }

        public static bool IsOwnAssemblyLoaded() => TombstackPlugin.IsAssemblyLoaded(OWN_ASSEMBLY);

        public static DependencyInfo[] GetDependencies() => Dependencies;

        public static List<DependencyInfo> GetMissingGitDependencies()
        {
            var missing = new List<DependencyInfo>();
            foreach (var dep in Dependencies)
            {
                if (dep.InstallMethod != DependencyInstallMethod.Git) continue;
                if (!TombstackPlugin.IsAssemblyLoaded(dep.AssemblyName)) missing.Add(dep);
            }
            return missing;
        }

        // -- Entry points ----------------------------------------------------

        /// <summary>
        /// Opens the SDK setup: install state and one Install button. The AnkleBreaker Welcome ships
        /// with the SDK, so this window is what a buyer sees before it exists.
        /// </summary>
        [MenuItem("Tools/AnkleBreaker/Dependencies Installer/Tombstack For Unity", priority = 100)]
        public static void OpenWindow() => TombstackDependencyWindow.ShowWindow();
    }

    /// <summary>
    /// The SDK setup, opened by itself while the SDK is missing and from CLICKME. It lives in the
    /// installer assembly — the one with no references and therefore nothing that can stop it
    /// compiling — so a user is never left with a broken editor and no way to fix it.
    /// </summary>
    public class TombstackDependencyWindow : EditorWindow
    {
        public static void ShowWindow()
        {
            var window = GetWindow<TombstackDependencyWindow>(true, "Tombstack For Unity — Dependencies");
            window.minSize = new Vector2(480f, 260f);
            window.Show();
        }

        private void OnEnable()
        {
            TombstackPluginInstaller.Changed += Repaint;
        }

        private void OnDisable()
        {
            TombstackPluginInstaller.Changed -= Repaint;
        }

        // OnDestroy, not OnDisable: a domain reload disables the window without closing it.
        private void OnDestroy() => TombstackDependenciesInstaller.NotifySetupClosed();

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Tombstack For Unity", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(
                "This asset installs and maintains the Tombstack SDK — crash, exception and session " +
                "telemetry for Unity games.",
                EditorStyles.wordWrappedLabel);
            EditorGUILayout.Space();

            bool unitySupported = TombstackPlugin.IsUnityVersionSupported;
            if (!unitySupported)
            {
                EditorGUILayout.HelpBox(
                    "The Tombstack SDK requires Unity " + TombstackPlugin.MinimumUnityVersion +
                    " or newer. This editor is " + Application.unityVersion +
                    ", so nothing can be installed here. Open the project in Unity 6.",
                    MessageType.Error);
            }

            foreach (var dep in TombstackDependenciesInstaller.GetDependencies())
            {
                bool installed = TombstackPlugin.IsAssemblyLoaded(dep.AssemblyName);
                using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField(dep.DisplayName, EditorStyles.boldLabel, GUILayout.Width(220f));
                    EditorGUILayout.LabelField(installed ? "Installed" : "MISSING", GUILayout.Width(80f));

                    using (new EditorGUI.DisabledScope(
                        installed || TombstackPluginInstaller.IsBusy || !unitySupported))
                    {
                        if (GUILayout.Button("Install", GUILayout.Width(90f)))
                            TombstackPluginInstaller.InstallLatest();
                    }
                }
            }

            if (TombstackPluginInstaller.IsBusy)
                EditorGUILayout.HelpBox(TombstackPluginInstaller.StatusMessage, MessageType.Info);
            else if (TombstackDependenciesInstaller.AllRequiredDepsInstalled() &&
                     !TombstackDependenciesInstaller.IsOwnAssemblyLoaded())
                EditorGUILayout.HelpBox(
                    "The SDK is installed but this asset's editor assembly is not loaded. Unity may " +
                    "still be compiling, or another script in the project has a compile error.",
                    MessageType.Warning);

            GUILayout.FlexibleSpace();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Tombstack website"))
                    Application.OpenURL(TombstackPlugin.WebsiteUrl);
                if (GUILayout.Button("I understand, don't ask again this session"))
                {
                    TombstackDependenciesInstaller.SetDismissed();
                    Close();
                }
            }
        }
    }
}
