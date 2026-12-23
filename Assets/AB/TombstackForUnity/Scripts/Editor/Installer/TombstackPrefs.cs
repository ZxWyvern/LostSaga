using UnityEditor;

namespace AnkleBreaker.TombstackForUnity.Installer.Editor
{
    /// <summary>
    /// Every persisted preference of this package, in one place so the keys cannot drift apart.
    /// All of them are per-machine (EditorPrefs) — none of them belong in a project a team shares.
    /// </summary>
    public static class TombstackPrefs
    {
        private const string KEY_AUTO_OPEN = "AB.TombstackForUnity.AutoOpenWhenMissing";
        private const string KEY_NOTIFY_UPDATES = "AB.TombstackForUnity.NotifyUpdates";
        private const string KEY_LAST_NOTIFIED = "AB.TombstackForUnity.LastNotifiedVersion";

        /// <summary>Open the SDK setup window when the SDK is missing (once per session, and
        /// dismissible for that session). Off means the user never wants to be interrupted again.</summary>
        public static bool AutoOpenWhenMissing
        {
            get => EditorPrefs.GetBool(KEY_AUTO_OPEN, true);
            set => EditorPrefs.SetBool(KEY_AUTO_OPEN, value);
        }

        /// <summary>Report a newer SDK version, at most once per version, never as a popup.</summary>
        public static bool NotifyUpdates
        {
            get => EditorPrefs.GetBool(KEY_NOTIFY_UPDATES, true);
            set => EditorPrefs.SetBool(KEY_NOTIFY_UPDATES, value);
        }

        /// <summary>Last version already reported, so a single release never nags twice.</summary>
        public static string LastNotifiedVersion
        {
            get => EditorPrefs.GetString(KEY_LAST_NOTIFIED, string.Empty);
            set => EditorPrefs.SetString(KEY_LAST_NOTIFIED, value ?? string.Empty);
        }

        /// <summary>Read by nothing in this version. Kept because an update leaves the previous
        /// version's hand-written CLICKME inspector script on disk until the CLICKME legacy cleanup (TombstackForUnityHubLegacy) deletes
        /// it, and that cleanup lives in this assembly: without this member the old file breaks the
        /// compile, and the cleanup never runs.</summary>
        public static bool SetupAssetPinged
        {
            get => EditorPrefs.GetBool("AB.TombstackForUnity.SetupAssetPinged", false);
            set => EditorPrefs.SetBool("AB.TombstackForUnity.SetupAssetPinged", value);
        }
    }
}
