using UnityEditor;
using UnityEngine;

namespace AnkleBreaker.TombstackForUnity.Installer.Editor
{
    /// <summary>
    /// What the stamped CLICKME hub needs from this package's own code, which it reaches by name
    /// (its config names <see cref="StatusLine"/> and the Tombstack Hub menu below).
    /// </summary>
    internal static class TombstackForUnityClickMe
    {
        private const string HUB_MENU = "Tools/AnkleBreaker/Tombstack For Unity/Tombstack Hub";

        /// <summary>
        /// The live line of the hub's Ready band. The Welcome declares no requirement (the SDK needs
        /// Unity 6 and its own install), so this line is where the SDK and link state show:
        /// installed is not the same as reporting.
        /// </summary>
        internal static string StatusLine()
        {
            if (!TombstackPlugin.IsUnityVersionSupported)
                return "The Tombstack SDK needs Unity " + TombstackPlugin.MinimumUnityVersion +
                       " or newer; this editor is " + Application.unityVersion;
            if (!TombstackDependenciesInstaller.AllRequiredDepsInstalled())
                return "Tombstack SDK not installed · Install or update SDK adds it (needs Git)";
            if (!TombstackDependenciesInstaller.IsOwnAssemblyLoaded())
                return "SDK " + TombstackPlugin.DescribeInstalled() +
                       " · this asset's editor code is not loaded: still compiling, or a compile error in the project";

            string line = "SDK " + TombstackPlugin.DescribeInstalled();
            var last = TombstackUpdateChecker.LastResult;
            if (last.HasValue && last.Value.Status == TombstackUpdateStatus.UpdateAvailable)
                line += " · v" + last.Value.LatestVersion + " available";

            // Unknown is silence, as in the Welcome's checklist: a step that could not be read is
            // never shown as a step the user failed to do.
            TombstackSetupSnapshot state = TombstackSetupState.Read();
            if (state.ReadyToReport)
                return line + " · linked" + (string.IsNullOrEmpty(state.LinkedGame) ? "" : " to " + state.LinkedGame) +
                       ", ready to report";
            if (state.ConfigHasToken == TombstackSetupAnswer.Yes && state.RuntimeCanLoadConfig == TombstackSetupAnswer.No)
                return line + " · token written, but a build would not find it: move " + state.ConfigPath +
                       " to a Resources folder as TombstackConfig.asset";
            if (state.ProjectLinked == TombstackSetupAnswer.No || state.ConfigHasToken == TombstackSetupAnswer.No)
                return line + " · not linked yet: sign in and link a game in the Tombstack Hub";
            return line;
        }

        /// <summary>The SDK's Hub has its own menu only once the SDK is in; this one is always
        /// there, and disabled until then.</summary>
        [MenuItem(HUB_MENU, false, 22)]
        private static void OpenHub() => TombstackPlugin.OpenHub();

        [MenuItem(HUB_MENU, true)]
        private static bool CanOpenHub() => TombstackPlugin.IsInstalled;
    }
}
