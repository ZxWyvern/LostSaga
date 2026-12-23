using System;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace AnkleBreaker.TombstackForUnity.Installer.Editor
{
    /// <summary>
    /// Installs and updates the Tombstack SDK through Package Manager.
    ///
    /// <para><b>Why installs are pinned to a tag.</b> Unity records the resolved commit of a git
    /// dependency in <c>packages-lock.json</c> and keeps honouring it, so adding the bare repository
    /// URL a second time is a no-op: the user clicks "Update" and nothing happens. Adding
    /// <c>...git#v0.19.1</c> changes the dependency string itself, which forces a re-resolve — and
    /// leaves the project on a version a teammate can reproduce.</para>
    /// </summary>
    public static class TombstackPluginInstaller
    {
        private const string LOG_PREFIX = "[Tombstack For Unity] ";

        // A git install ends in a domain reload, which wipes the AddRequest mid-flight. The target
        // is mirrored here so the outcome can still be reported after the reload lands.
        private const string SESSION_PENDING = "AB.TombstackForUnity.PendingInstall";

        // Editor uptime when the pending install started. It lives beside the target because the
        // deadline has to survive the reloads it is bounding — held in a field it would restart at
        // every one, and a timeout that keeps restarting is not a timeout.
        private const string SESSION_STARTED = "AB.TombstackForUnity.PendingInstallStartedAt";

        private static AddRequest _request;

        // InstallLatest resolves the tag over the network before it can call Client.Add, and that
        // gap is long enough for a second click to slip through _request's null check.
        private static bool _resolvingLatest;

        // Ceiling on the settling wait, for the case where no domain reload ever comes and the
        // package never becomes visible either. Generous: what it waits for is a recompile of the
        // whole project, which on a large one is not quick.
        private const double SETTLE_TIMEOUT_SECONDS = 300.0;
        private const double SETTLE_INTERVAL_SECONDS = 0.25;

        private static double _nextSettleProbe;

        /// <summary>An install or update is running; UI should disable its action buttons.</summary>
        public static bool IsBusy => _request != null || _resolvingLatest || !string.IsNullOrEmpty(PendingTarget);

        /// <summary>What the current operation is doing, for a status line. Empty when idle.</summary>
        public static string StatusMessage { get; private set; } = string.Empty;

        /// <summary>Raised whenever <see cref="IsBusy"/> or <see cref="StatusMessage"/> changes.</summary>
        public static event Action Changed;

        private static string PendingTarget
        {
            get => SessionState.GetString(SESSION_PENDING, string.Empty);
            set => SessionState.SetString(SESSION_PENDING, value ?? string.Empty);
        }

        private static float PendingStartedAt
        {
            get => SessionState.GetFloat(SESSION_STARTED, 0f);
            set => SessionState.SetFloat(SESSION_STARTED, value);
        }

        private static bool SettleExpired =>
            EditorApplication.timeSinceStartup > PendingStartedAt + SETTLE_TIMEOUT_SECONDS;

        /// <summary>
        /// Resolves the newest published tag, then installs or updates the SDK to it. Falls back to
        /// the repository's default branch when GitHub cannot be reached, so a user offline behind a
        /// proxy still ends up with a working SDK rather than an error.
        /// </summary>
        public static void InstallLatest()
        {
            if (IsBusy) return;
            if (!CheckUnityVersion()) return;

            _resolvingLatest = true;
            SetStatus("Looking up the latest version...");
            TombstackUpdateChecker.Check(force: true, callback: result =>
            {
                _resolvingLatest = false;
                string tag = result.LatestTag;
                if (string.IsNullOrEmpty(tag))
                {
                    Debug.LogWarning(LOG_PREFIX + "Could not determine the latest version (" +
                        (result.Error ?? "unknown reason") +
                        "). Installing from the repository's default branch instead.");
                }
                Install(tag);
            });
        }

        /// <summary>
        /// Installs the SDK at <paramref name="versionTag"/> (e.g. "v0.19.1"), or from the default
        /// branch when null.
        /// </summary>
        public static void Install(string versionTag)
        {
            if (_request != null)
            {
                Debug.LogWarning(LOG_PREFIX + "An install is already running.");
                return;
            }
            if (!CheckUnityVersion()) return;

            string url = string.IsNullOrEmpty(versionTag)
                ? TombstackPlugin.GitUrl
                : TombstackPlugin.GitUrl + "#" + versionTag;

            string label = string.IsNullOrEmpty(versionTag) ? "latest commit" : versionTag;
            Debug.Log(LOG_PREFIX + "Installing " + TombstackPlugin.DisplayName + " (" + label + ") from " + url);

            PendingTarget = url;
            PendingStartedAt = (float)EditorApplication.timeSinceStartup;
            SetStatus("Installing " + label + "...");

            try
            {
                _request = Client.Add(url);
            }
            catch (Exception e)
            {
                PendingTarget = string.Empty;
                SetStatus(string.Empty);
                Debug.LogError(LOG_PREFIX + "Package Manager refused the request: " + e.Message);
                return;
            }

            EditorApplication.update += Poll;
        }

        /// <summary>
        /// Refuses to start on an editor the SDK cannot run on.
        ///
        /// <para>Package Manager would refuse it too, but with an error about a package version
        /// constraint that says nothing about what to do. Failing here says the actual thing.</para>
        /// </summary>
        private static bool CheckUnityVersion()
        {
            if (TombstackPlugin.IsUnityVersionSupported) return true;

            Debug.LogError(LOG_PREFIX + TombstackPlugin.DisplayName + " requires Unity " +
                TombstackPlugin.MinimumUnityVersion + " or newer; this editor is " +
                Application.unityVersion + ". Open the project in Unity 6 to install the SDK. " +
                "This asset stays importable on older editors so it can tell you exactly this.");
            return false;
        }

        private static void Poll()
        {
            var request = _request;
            if (request == null)
            {
                EditorApplication.update -= Poll;
                return;
            }
            if (!request.IsCompleted) return;

            EditorApplication.update -= Poll;
            _request = null;

            if (request.Status != StatusCode.Success)
            {
                PendingTarget = string.Empty;
                Debug.LogError(LOG_PREFIX + "Install failed: " + request.Error?.message + Hint(request.Error));
                SetStatus(string.Empty);
                return;
            }

            var package = request.Result;
            Debug.Log(LOG_PREFIX + "Package Manager resolved " + package.displayName + " " + package.version + ".");
            // The freshly installed version is now the installed one; a stale cached check would
            // otherwise keep the "update available" banner up until it expires.
            TombstackUpdateChecker.ClearCache();
            BeginSettling();
        }

        /// <summary>
        /// Holds the operation open between Package Manager saying "done" and the project actually
        /// showing the package.
        ///
        /// <para>Those are not the same moment, and the gap is the whole width of an import plus a
        /// recompile. Measured at the instant <see cref="AddRequest"/> reports
        /// <see cref="StatusCode.Success"/>: <c>PackageInfo.FindForAssetPath</c> still answers null
        /// and the SDK assembly is not loaded, so <see cref="TombstackPlugin.IsInstalled"/> is
        /// <c>false</c>. Declaring the install finished here repainted every listening window back to
        /// "not installed" — with a live Install button — at the exact second the console announced
        /// success, which reads as a failure and invites a second click that fires a second
        /// <c>Client.Add</c> into a recompiling editor.</para>
        ///
        /// <para>So the operation stays busy until <see cref="PollSettling"/> sees the project catch
        /// up. The usual course is that the domain reload interrupts that wait;
        /// <see cref="ResumePendingAfterReload"/> re-arms it on the other side, and the deadline it
        /// checks against is the one the install started, so a stuck "Working" card is not a possible
        /// end state either way.</para>
        /// </summary>
        private static void BeginSettling()
        {
            _nextSettleProbe = 0.0;
            SetStatus("Waiting for Unity to import and recompile...");
            EditorApplication.update -= PollSettling;
            EditorApplication.update += PollSettling;
        }

        private static void PollSettling()
        {
            if (string.IsNullOrEmpty(PendingTarget))
            {
                // A reload already ran and ReportPendingAfterReload finished the job.
                EditorApplication.update -= PollSettling;
                return;
            }

            // Probing walks the package list and the loaded assemblies, which is too much to do on
            // every editor frame for a wait that is normally over in one or two.
            double now = EditorApplication.timeSinceStartup;
            if (now < _nextSettleProbe) return;
            _nextSettleProbe = now + SETTLE_INTERVAL_SECONDS;

            TombstackPlugin.Refresh();
            bool visible = TombstackPlugin.IsInstalled;
            if (!visible && !SettleExpired) return;

            EditorApplication.update -= PollSettling;
            Finish(visible, PendingTarget);
        }

        /// <summary>
        /// Ends an install, from whichever side observed the project catch up. Both caches are dropped
        /// <b>before</b> the change is announced: the status card re-probes on its own, but the setup
        /// checklist reads a snapshot that is up to two seconds old, so announcing first let step 1
        /// render "not installed" underneath a card that already said "Installed".
        /// </summary>
        private static void Finish(bool installed, string target)
        {
            PendingTarget = string.Empty;
            TombstackPlugin.Refresh();
            TombstackSetupState.Refresh();

            if (installed)
            {
                Debug.Log(LOG_PREFIX + TombstackPlugin.DisplayName + " " +
                          TombstackPlugin.DescribeInstalled() + " is installed. " +
                          "Next: sign in and link this project from Window > Tombstack > Hub.");
                TombstackUpdateChecker.ClearCache();
            }
            else
            {
                Debug.LogWarning(LOG_PREFIX + "The install of " + target +
                                 " did not complete. Check the console above for the Package Manager error.");
            }

            SetStatus(string.Empty);
        }

        private static string Hint(UnityEditor.PackageManager.Error error)
        {
            string message = error?.message ?? string.Empty;
            if (message.IndexOf("git", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "\nUnity installs git packages with the git command line client. Install git, " +
                       "make sure it is on the PATH, and restart Unity — Package Manager only reads " +
                       "the PATH at editor startup. Alternatively, download the tarball from " +
                       TombstackPlugin.DownloadUrl + " and add it with " +
                       "Package Manager > + > Add package from tarball.";
            }
            return string.Empty;
        }

        /// <summary>
        /// Picks an install back up after the domain reload it was waiting for — which is the ordinary
        /// success path, because the package landing is what triggers the recompile that wipes
        /// <see cref="_request"/>. Without this the install would never be concluded at all.
        ///
        /// <para>It re-arms the wait rather than concluding here, and it deliberately does not use
        /// <c>EditorApplication.delayCall</c>: a delayCall registered this early was measured never
        /// firing, so anything that depended on it silently never happened. <c>EditorApplication.update</c>
        /// is the tick that is reliably running by the time this matters, and it is the same mechanism
        /// the in-flight poll already rides on. <see cref="PollSettling"/> then sees the package and
        /// closes the operation out on its next probe.</para>
        ///
        /// <para>Re-arming also handles the reload that is <i>not</i> this install's: a script edit can
        /// land first, and calling the install failed on somebody else's reload would be a false alarm
        /// about work still on its way. The deadline started with the install and survives reloads, so
        /// it is what decides when to give up.</para>
        /// </summary>
        [InitializeOnLoadMethod]
        private static void ResumePendingAfterReload()
        {
            if (string.IsNullOrEmpty(PendingTarget)) return;
            BeginSettling();
        }

        /// <summary>Opens Package Manager on the installed SDK so the user can remove or inspect it.</summary>
        public static void OpenInPackageManager()
        {
            UnityEditor.PackageManager.UI.Window.Open(TombstackPlugin.PackageId);
        }

        private static void SetStatus(string message)
        {
            StatusMessage = message ?? string.Empty;
            Changed?.Invoke();
        }
    }
}
