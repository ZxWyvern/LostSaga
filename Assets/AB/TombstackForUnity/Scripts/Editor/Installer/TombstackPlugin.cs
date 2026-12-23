using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace AnkleBreaker.TombstackForUnity.Installer.Editor
{
    /// <summary>
    /// Single source of truth about the Tombstack SDK: what it is called, where it comes from,
    /// and whether a copy of it is present in this project.
    ///
    /// <para>Nothing here references the SDK's own assemblies. That is the point — this type must
    /// keep compiling while the SDK is <b>absent</b>, which is the state it exists to describe and
    /// the state every user is in before their first install.</para>
    /// </summary>
    public static class TombstackPlugin
    {
        // -- Identity -------------------------------------------------------

        /// <summary>UPM id, as declared by the SDK's package.json.</summary>
        public const string PackageId = "com.anklebreaker.tombstack";

        public const string DisplayName = "Tombstack";

        /// <summary>Runtime assembly shipped by the SDK — the one that ends up in a player build.
        /// Probing loaded assemblies also detects a copy dropped straight into Assets/, which
        /// Package Manager knows nothing about.</summary>
        public const string RuntimeAssemblyName = "AnkleBreaker.Tombstack";

        /// <summary>Editor assembly shipped by the SDK (Hub, Sign In, Project Settings).</summary>
        public const string EditorAssemblyName = "AnkleBreaker.Tombstack.Editor";

        // -- Where it comes from --------------------------------------------

        public const string GitUrl = "https://github.com/AnkleBreaker-Studio/tombstack-unity.git";
        public const string RepositoryUrl = "https://github.com/AnkleBreaker-Studio/tombstack-unity";
        public const string IssuesUrl = RepositoryUrl + "/issues";

        /// <summary>
        /// Changelog on the stable branch, which for this repository is <c>main</c> — day-to-day work
        /// lands on <c>Development</c> and reaches <c>main</c> only when a version is cut.
        ///
        /// <para>A buyer follows this link to decide whether an update is worth taking, so it has to
        /// describe the versions this package actually installs. Pointed at the development branch it
        /// would list changes that are in no tag yet, which reads as an update that does not exist.</para>
        /// </summary>
        public const string ChangelogUrl = RepositoryUrl + "/blob/main/CHANGELOG.md";

        /// <summary>
        /// Tags, not releases.
        ///
        /// <para>The SDK repository publishes GitHub <i>releases</i> only sporadically — the newest
        /// one is v0.9.0 while the newest <i>tag</i> is an order of magnitude further along. A
        /// checker built on <c>/releases/latest</c> would therefore offer to "update" every user to
        /// a version a year behind the one the download page hands out. The tag list is what
        /// actually tracks the SDK, so that is what this package reads.</para>
        /// </summary>
        public const string TagsApiUrl =
            "https://api.github.com/repos/AnkleBreaker-Studio/tombstack-unity/tags?per_page=100";

        // -- The service ----------------------------------------------------

        public const string WebsiteUrl = "https://tombstack.com";
        public const string DownloadUrl = "https://tombstack.com/download";
        public const string DashboardUrl = "https://tombstack.com";

        /// <summary>Terms, privacy and pricing for the hosted service. Submission guideline 1.5.c
        /// wants third-party API terms and costs on the listing <i>and</i> in the documentation,
        /// so the docs link them instead of paraphrasing them.</summary>
        public const string PricingUrl = WebsiteUrl + "/pricing";

        public const string TermsUrl = WebsiteUrl + "/terms";

        public const string PrivacyUrl = WebsiteUrl + "/privacy";

        /// <summary>
        /// The dashboard's game list, and the only place a game can be created — through its
        /// <b>New game</b> button.
        ///
        /// <para>This matters for setup step 3: the Hub's Connection tab can only <i>pick</i> a game
        /// that already exists, and a fresh account owns none, so its game dropdown reads
        /// "— no games —" and LINK THIS PROJECT has nothing to link to. Sending the user here is what
        /// unblocks that.</para>
        ///
        /// <para>Deliberately not <c>/games/new</c>: that path matches the <c>/games/[gameId]</c>
        /// route with the id "new", so it answers 200 and then shows a game that does not exist.</para>
        /// </summary>
        public const string GamesUrl = DashboardUrl + "/games";

        public const string NativeSdkUrl = "https://github.com/AnkleBreaker-Studio/tombstack-native";
        public const string PublisherUrl = "https://assetstore.unity.com/publishers/101837";
        public const string StudioUrl = "https://www.anklebreaker-studio.com";

        /// <summary>Free while a game stays under this many peak concurrent users.</summary>
        public const int FreeTierCcu = 10;

        // -- What it adds to the editor once installed ----------------------

        public const string HubMenuPath = "Window/Tombstack/Hub";
        public const string SignInMenuPath = "Window/Tombstack/Sign In";

        /// <summary>Settings page the SDK registers, for <c>SettingsService.OpenProjectSettings</c>.</summary>
        public const string ProjectSettingsPath = "Project/Tombstack";

        // Resolved by name because this assembly must not reference the SDK. Used only as a
        // fallback when the menu route fails — see OpenHub.
        private const string HubWindowType = "AnkleBreaker.Tombstack.Editor.TombstackHubWindow";
        private const string SignInWindowType = "AnkleBreaker.Tombstack.Editor.TombstackSignInWindow";

        /// <summary>Prefix of an SDK token, so the docs and the Hub agree on what one looks like.</summary>
        public const string TokenPrefix = "tmb_";

        // -- Unity version --------------------------------------------------

        /// <summary>
        /// The SDK's package.json declares <c>"unity": "6000.0"</c>, so Package Manager refuses it
        /// on anything older. This package still compiles and opens on 2022.3 — being able to say
        /// <i>why</i> nothing will install is worth more than failing to import at all.
        /// </summary>
        public const string MinimumUnityVersion = "6000.0";

        /// <summary>True when this editor can actually resolve the SDK.</summary>
        public static bool IsUnityVersionSupported => UnityMajor >= 6000;

        /// <summary>Leading version number of the running editor ("6000" for Unity 6, "2022" for
        /// 2022.3). Zero when it cannot be read, which is treated as unsupported.</summary>
        private static int UnityMajor
        {
            get
            {
                string version = Application.unityVersion;
                if (string.IsNullOrEmpty(version)) return 0;
                int end = 0;
                while (end < version.Length && char.IsDigit(version[end])) end++;
                return end == 0 ? 0 : int.Parse(version.Substring(0, end));
            }
        }

        /// <summary>One-liner for the Unity requirement, for status cards and callouts.</summary>
        public static string DescribeUnityRequirement()
            => IsUnityVersionSupported
                ? "Unity " + Application.unityVersion
                : "Unity " + Application.unityVersion + " — the SDK requires Unity " +
                  MinimumUnityVersion + " or newer";

        // -- Presence -------------------------------------------------------

        // Every probe below is cached until Refresh(). Installing, updating or removing a UPM
        // package triggers a domain reload, which resets these fields on its own, so the cache
        // cannot outlive the state it describes.
        private static bool _probed;
        private static PackageInfo _package;
        private static bool _assemblyLoaded;

        /// <summary>The SDK is present, whether through Package Manager or as loose files.</summary>
        public static bool IsInstalled
        {
            get { Probe(); return _package != null || _assemblyLoaded; }
        }

        /// <summary>Package Manager owns this copy, so this package can update it in one click.</summary>
        public static bool IsManagedByPackageManager
        {
            get { Probe(); return _package != null; }
        }

        /// <summary>Installed version, or null when the SDK is missing or was copied into Assets/
        /// (loose files carry no version Unity can report).</summary>
        public static string InstalledVersion
        {
            get { Probe(); return _package?.version; }
        }

        /// <summary>Where Package Manager resolved this copy from — a git URL, a tarball, a local
        /// folder. Null when the SDK is missing or unmanaged.</summary>
        public static string InstalledSource
        {
            get { Probe(); return _package?.packageId; }
        }

        /// <summary>Human-readable one-liner for the installed state, for status cards.</summary>
        public static string DescribeInstalled()
        {
            Probe();
            if (_package != null) return "v" + _package.version;
            if (_assemblyLoaded) return "installed (not managed by Package Manager)";
            return "not installed";
        }

        /// <summary>Drops the cached probe. Call after any operation that could have changed the
        /// project's packages without a domain reload having happened yet.</summary>
        public static void Refresh() => _probed = false;

        private static void Probe()
        {
            if (_probed) return;
            _probed = true;
            _package = FindPackage();
            _assemblyLoaded = FindAssembly(RuntimeAssemblyName) != null;
        }

        private static PackageInfo FindPackage()
        {
            // The asset-path form is the cheap, long-standing probe and covers every UPM install
            // shape (registry, git, tarball, local, embedded). Fall back to the assembly form so an
            // SDK relocated by the user is still recognised.
            try
            {
                var info = PackageInfo.FindForAssetPath("Packages/" + PackageId + "/package.json");
                if (info != null) return info;

                var assembly = FindAssembly(RuntimeAssemblyName);
                return assembly != null ? PackageInfo.FindForAssembly(assembly) : null;
            }
            catch (Exception)
            {
                // Package Manager is unavailable this early in some editor states; absent is the
                // honest answer, and the next Refresh() will ask again.
                return null;
            }
        }

        private static Assembly FindAssembly(string assemblyName)
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == assemblyName);
        }

        /// <summary>True when <paramref name="assemblyName"/> is compiled and loaded right now.</summary>
        public static bool IsAssemblyLoaded(string assemblyName)
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .Any(a => a.GetName().Name == assemblyName);
        }

        // -- Opening the SDK's windows --------------------------------------

        /// <summary>Opens the Tombstack Hub — sign-in state, project linking, live metrics.</summary>
        /// <returns>False when the SDK is absent or its window could not be opened.</returns>
        public static bool OpenHub() => OpenWindow(HubMenuPath, HubWindowType, "Tombstack Hub");

        /// <summary>Opens the Tombstack sign-in window.</summary>
        public static bool OpenSignIn() => OpenWindow(SignInMenuPath, SignInWindowType, "Tombstack");

        /// <summary>Opens Project Settings on the SDK's page.</summary>
        public static bool OpenProjectSettings()
        {
            if (!IsInstalled)
            {
                Warn("Project Settings > Tombstack only exists once the SDK is installed.");
                return false;
            }
            try
            {
                UnityEditor.SettingsService.OpenProjectSettings(ProjectSettingsPath);
                return true;
            }
            catch (Exception e)
            {
                Warn("Could not open Project Settings: " + e.Message);
                return false;
            }
        }

        /// <summary>
        /// Window type first, menu path only as a last resort.
        ///
        /// <para>The order is the whole point. <c>ExecuteMenuItem</c> does not fail quietly: handed a
        /// path Unity does not know, it writes a console <b>error</b> — measured on 6000.0.68f1,
        /// <c>ExecuteMenuItem failed because there is no menu named '…'</c> — and the SDK's menus do
        /// not exist until the SDK does. Trying the menu first therefore printed a red line blaming
        /// this package every time someone opened the manual before installing, on buttons that then
        /// went on to do exactly what they promised.</para>
        ///
        /// <para>Reflection also covers the gap the menu cannot: a menu item registered by a freshly
        /// installed assembly is absent from Unity's menu table until the domain reloads. The menu
        /// stays behind it as the route that survives the SDK renaming a class — gated on the SDK
        /// being present, so it can only run where it has a chance of succeeding.</para>
        /// </summary>
        private static bool OpenWindow(string menuPath, string typeName, string title)
        {
            if (OpenByType(typeName, title)) return true;
            if (IsInstalled && UnityEditor.EditorApplication.ExecuteMenuItem(menuPath)) return true;

            Warn(IsInstalled
                ? title + " could not be opened even though the " + DisplayName + " SDK is installed. " +
                  "Unity may still be compiling; if it persists, the SDK moved the window and this " +
                  "package needs updating."
                : title + " is unavailable — the " + DisplayName + " SDK is not installed. Use " +
                  "Tools > AnkleBreaker > Tombstack For Unity > Install or Update SDK.");
            return false;
        }

        private static bool OpenByType(string typeName, string title)
        {
            try
            {
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (assembly.GetName().Name != EditorAssemblyName) continue;
                    var type = assembly.GetType(typeName);
                    if (type == null) break;

                    // The SDK exposes a public static Open() on both windows; it sets the title and
                    // min size the SDK wants. Only fall back to a bare GetWindow if it is gone.
                    var open = type.GetMethod("Open", BindingFlags.Public | BindingFlags.Static,
                        null, Type.EmptyTypes, null);
                    if (open != null)
                    {
                        open.Invoke(null, null);
                        return true;
                    }

                    UnityEditor.EditorWindow.GetWindow(type, false, title).Show();
                    return true;
                }
            }
            catch (Exception e)
            {
                // Said out loud, then the menu still gets its turn: a window the SDK moved is the
                // one case the menu route was kept for.
                Warn("Could not open " + title + " by type: " + e.Message);
            }
            return false;
        }

        private static void Warn(string message) => Debug.LogWarning("[Tombstack For Unity] " + message);
    }
}
