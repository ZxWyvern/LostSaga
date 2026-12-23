using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnkleBreaker.Tombstack;
using UnityEngine;
using TombstackSdk = AnkleBreaker.Tombstack.Tombstack;

namespace AnkleBreaker.TombstackForUnity.Examples
{
    /// <summary>
    /// Fires every kind of signal the Tombstack SDK captures, so the integration can be proved
    /// without writing anything first: press Play and this component throws an unhandled exception
    /// on its own, and each Inspector button fires one other kind of signal on demand.
    ///
    /// <para><b>It is a test fixture, not a piece of a game.</b> Every method on it exists to make
    /// something go wrong on purpose — throw, fault a Task, freeze the main thread, kill the
    /// process — so that the dashboard has something to show. Nothing else in the asset
    /// references it: once a report has arrived, deleting the <c>Examples</c> folder removes it
    /// completely.</para>
    ///
    /// <para>Every method below is a one-liner against the SDK's public surface, which is the second
    /// thing this component is for: it doubles as the sample code for <c>ReportException</c>,
    /// <c>ReportBug</c>, <c>TrackEvent</c>, <c>AddBreadcrumb</c> and the rest. Read it top to bottom
    /// and you have the API.</para>
    ///
    /// <para>The buttons live in the custom Inspector, but the methods are public and parameterless
    /// on purpose: in a build, where no Inspector exists, the same component can be driven from a UI
    /// Button's UnityEvent. That matters for the two signals an editor cannot honestly test — a
    /// forced crash and the unclean shutdown it is detected as on the next launch.</para>
    /// </summary>
    [AddComponentMenu("Tombstack/Tombstack Demo")]
    [DisallowMultipleComponent]
    public sealed class TombstackDemo : MonoBehaviour
    {
        private const string LOG_PREFIX = "[Tombstack Demo] ";

        [Header("Exceptions")]
        [Tooltip("Message carried by the thrown and reported exceptions.")]
        [SerializeField] private string _exceptionMessage = "Tombstack demo exception";

        [Tooltip("Throw an unhandled exception shortly after this scene starts playing, so that " +
                 "pressing Play is the whole test. Skipped, with the reason in the console, when " +
                 "that exception would not be captured - a red line that reaches no dashboard " +
                 "looks like a broken integration rather than a proof of one.")]
        [SerializeField] private bool _throwOnStart = true;

        [Tooltip("Seconds to wait before that automatic throw. The delay is what puts the SDK's " +
                 "readiness line in the console first, so the exception under it reads as the test " +
                 "firing rather than as the package failing to start.")]
        [Range(0f, 10f)]
        [SerializeField] private float _throwOnStartDelay = 1f;

        [Tooltip("Seconds to block the main thread when testing app-hang detection. The SDK reports " +
                 "a hang once the thread recovers, above the threshold set on the config asset " +
                 "(5 seconds by default). The editor is frozen for the whole duration.")]
        [Range(1f, 30f)]
        [SerializeField] private float _hangSeconds = 8f;

        [Header("Bug report")]
        [Tooltip("Body of the bug report, as a player would have typed it.")]
        [TextArea(2, 4)]
        [SerializeField] private string _bugReportMessage = "The door in the tutorial will not open.";

        [Tooltip("Optional category label shown beside the report on the dashboard.")]
        [SerializeField] private string _bugReportCategory = "demo";

        [Header("Analytics")]
        [Tooltip("Name of the tracked event, as it appears under Analytics on the dashboard.")]
        [SerializeField] private string _eventName = "demo_button_pressed";

        [Tooltip("Name of the tracked metric.")]
        [SerializeField] private string _metricName = "demo.value";

        [Tooltip("Value sent with the metric.")]
        [SerializeField] private double _metricValue = 42d;

        [Tooltip("Message added to the breadcrumb trail. Breadcrumbs are attached to the next crash " +
                 "or bug report rather than shown on their own.")]
        [SerializeField] private string _breadcrumbMessage = "Entered the boss arena";

        [Header("Player")]
        [Tooltip("Player id associated with everything reported from here on.")]
        [SerializeField] private string _userId = "demo-player-1";

        /// <summary>
        /// Says once, in the console, whether the SDK actually came up — the question every button
        /// below depends on, and the one a dashboard cannot answer when the answer is "it never
        /// started".
        /// </summary>
        private void Start()
        {
            var diagnostics = TombstackSdk.GetDiagnostics();
            if (!diagnostics.Initialized)
            {
                Debug.LogWarning(LOG_PREFIX + "The SDK is not initialized. Nothing pressed here will " +
                                 "reach the dashboard. Link this project from the Tombstack Hub, or " +
                                 "call Tombstack.Init yourself if you are not using the config asset.");
                return;
            }

            Debug.Log(LOG_PREFIX + "SDK ready - sending to " + diagnostics.Endpoint +
                      " (environment: " + diagnostics.Environment + ", consent: " +
                      diagnostics.ConsentGranted + "). Press a button in the Inspector.");

            if (_throwOnStart) StartCoroutine(ThrowOnStart());
        }

        /// <summary>
        /// The automatic half of the test: entering Play Mode is enough, no button needed. Same
        /// unhandled throw as the first button, moved to startup because the shortest honest proof
        /// of a crash reporter is one that asks for nothing but Play.
        /// </summary>
        private IEnumerator ThrowOnStart()
        {
            string dropped = WhyAnUnhandledThrowWouldBeDropped();
            if (dropped != null)
            {
                Debug.LogWarning(LOG_PREFIX + "Not throwing on start: " + dropped + " The exception " +
                                 "would be a red line in this console and nothing on the dashboard, " +
                                 "which reads as a broken integration. Use 'Report a caught " +
                                 "exception' instead - that one sends either way.");
                yield break;
            }

            Debug.Log(LOG_PREFIX + "Throwing an unhandled exception in " + _throwOnStartDelay +
                      "s. It is deliberate: this scene is the integration test, and the exception " +
                      "below is what should reach your dashboard a few seconds later.");

            yield return new WaitForSeconds(_throwOnStartDelay);
            throw new Exception(_exceptionMessage + " (thrown on start)");
        }

        /// <summary>
        /// Why an automatically captured exception would go nowhere, or null when it would arrive.
        /// Three settings each silence capture completely, and all three look identical from the
        /// outside: the exception is logged and the dashboard stays empty.
        /// </summary>
        private static string WhyAnUnhandledThrowWouldBeDropped()
        {
            if (!TombstackSdk.GetDiagnostics().ConsentGranted)
            {
                return "Require Consent is on and consent has not been granted, so nothing at all " +
                       "is captured yet.";
            }

            // Loaded by name, the way the SDK loads it at startup rather than by asset path. A game
            // that called Init from code has no config to read, and the SDK's defaults do capture.
            var config = Resources.Load<TombstackConfigSO>("TombstackConfig");
            if (config == null) return null;

            if (!config.AutoCaptureExceptions)
            {
                return "Auto Capture Exceptions is off on the config asset, so unhandled exceptions " +
                       "are not reported at all.";
            }

            if (Application.isEditor && !config.SendExceptionsInEditor)
            {
                return "Send Exceptions In Editor is off on the config asset, so automatic capture " +
                       "is muted here - a build would report it.";
            }

            return null;
        }

        // -- Exceptions and crashes ------------------------------------------

        /// <summary>
        /// Throws from the game loop with nothing to catch it — the case automatic capture exists
        /// for. Unity logs it, the SDK uploads it with the session log and the breadcrumb trail
        /// attached, and it appears on the dashboard within a few seconds.
        /// </summary>
        public void ThrowUnhandledException()
        {
            if (!RequirePlayMode("throw an unhandled exception")) return;
            StartCoroutine(ThrowNextFrame());
        }

        // Thrown a frame later rather than inside the caller. An Inspector button calling straight
        // into a throw unwinds through the editor's own GUI code, which both corrupts the layout
        // being drawn and puts the editor's stack trace on the dashboard instead of the game's.
        private IEnumerator ThrowNextFrame()
        {
            yield return null;
            throw new Exception(_exceptionMessage);
        }

        /// <summary>
        /// The other half of exception reporting: something the game caught itself and still wants
        /// on the dashboard. Reports regardless of the Auto Capture Exceptions toggle, and
        /// regardless of Send Exceptions In Editor.
        /// </summary>
        public void ReportCaughtException()
        {
            if (!RequirePlayMode("report a caught exception")) return;

            try
            {
                throw new InvalidOperationException(_exceptionMessage + " (caught)");
            }
            catch (Exception e)
            {
                TombstackSdk.ReportException(e);
                Debug.Log(LOG_PREFIX + "Reported a caught exception.");
            }
        }

        /// <summary>
        /// Faults a <see cref="Task"/> nobody awaits. A separate capture path from the Unity log —
        /// worth its own button because a game that uses async/await can lose exceptions here and
        /// nowhere else.
        /// </summary>
        public void ThrowUnobservedTaskException()
        {
            if (!RequirePlayMode("raise an unobserved Task exception")) return;
            StartCoroutine(RaiseUnobservedTaskException());
        }

        private IEnumerator RaiseUnobservedTaskException()
        {
            StartFaultedTask();
            yield return new WaitForSeconds(0.5f);

            // The runtime only notices that nobody observed the exception when the Task is
            // finalized, so the collection is forced here. Left to chance it fires at whatever
            // unrelated allocation triggers the next GC, which reads as "the button did nothing".
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            Debug.Log(LOG_PREFIX + "Raised an unobserved Task exception.");
        }

        // Kept out of the coroutine so the Task reference goes out of scope immediately and the
        // forced collection above can actually reclaim it.
        private void StartFaultedTask()
        {
            Task.Run(() => throw new InvalidOperationException(_exceptionMessage + " (unobserved Task)"));
        }

        /// <summary>
        /// A plain <c>Debug.LogError</c>. It does <b>not</b> become a report of its own: the SDK
        /// turns every non-exception log line into a breadcrumb and a line in the rolling session
        /// log, which is what you find attached to the next crash or bug report.
        /// </summary>
        public void LogError()
        {
            if (!RequirePlayMode("log an error")) return;
            Debug.LogError(LOG_PREFIX + "Demo error line - this becomes a breadcrumb, not a report.");
        }

        /// <summary>
        /// Blocks the main thread past the app-hang threshold. The watchdog reports a
        /// <c>tmb.app_hang</c> analytics event once the thread recovers, with the duration and the
        /// scene it happened in. The whole editor is frozen while this runs.
        /// </summary>
        public void HangMainThread()
        {
            if (!RequirePlayMode("hang the main thread")) return;

            int milliseconds = Mathf.RoundToInt(Mathf.Clamp(_hangSeconds, 1f, 30f) * 1000f);
            Thread.Sleep(milliseconds);
            Debug.Log(LOG_PREFIX + "Main thread was blocked for " + (milliseconds / 1000f) +
                      "s. A tmb.app_hang event is reported if that cleared the configured threshold.");
        }

        /// <summary>
        /// Kills the process on the spot, the way a native crash does.
        ///
        /// <para>There is no native crash handler in the SDK yet, so this crash is not reported as
        /// it happens. It is reported on the <b>next</b> launch instead: the session marker left
        /// behind on disk is found un-cleared, and the previous session is reported as an unclean
        /// shutdown with its log preserved. Pressing this in the editor terminates the editor.</para>
        /// </summary>
        public void ForceCrash()
        {
            if (!RequirePlayMode("force a crash")) return;
            Debug.Log(LOG_PREFIX + "Forcing a crash. The next launch reports the unclean shutdown.");
            UnityEngine.Diagnostics.Utils.ForceCrash(UnityEngine.Diagnostics.ForcedCrashCategory.Abort);
        }

        // -- Player reports --------------------------------------------------

        /// <summary>
        /// Files a bug report the way an in-game feedback form would, with the breadcrumb trail, the
        /// session log and a screenshot of the current frame attached. Persisted to disk until it is
        /// delivered, so it survives a player closing the game straight afterwards.
        /// </summary>
        public void SendBugReport()
        {
            if (!RequirePlayMode("send a bug report")) return;

            TombstackSdk.ReportBug(_bugReportMessage, _bugReportCategory);
            Debug.Log(LOG_PREFIX + "Sent a bug report.");
        }

        // -- Analytics -------------------------------------------------------

        /// <summary>Tracks a named event with flat string properties.</summary>
        public void TrackEvent()
        {
            if (!RequirePlayMode("track an event")) return;

            TombstackSdk.TrackEvent(_eventName, new Dictionary<string, string>
            {
                { "source", "demo-scene" },
                { "scene", gameObject.scene.name },
            });
            Debug.Log(LOG_PREFIX + "Tracked event '" + _eventName + "'.");
        }

        /// <summary>Tracks a numeric metric — anything you want charted over time.</summary>
        public void TrackMetric()
        {
            if (!RequirePlayMode("track a metric")) return;

            TombstackSdk.TrackMetric(_metricName, _metricValue);
            Debug.Log(LOG_PREFIX + "Tracked metric '" + _metricName + "' = " + _metricValue + ".");
        }

        /// <summary>
        /// Adds one line to the breadcrumb trail. Breadcrumbs are never shipped on their own — they
        /// ride along with the next crash or bug report, which is what makes them worth leaving.
        /// </summary>
        public void AddBreadcrumb()
        {
            if (!RequirePlayMode("add a breadcrumb")) return;

            TombstackSdk.AddBreadcrumb(_breadcrumbMessage, BreadcrumbLevel.Info, "demo");
            Debug.Log(LOG_PREFIX + "Added a breadcrumb. It ships with the next report.");
        }

        // -- Session and identity --------------------------------------------

        /// <summary>
        /// Names the player behind everything reported from here on. Without it reports carry a
        /// device-derived provisional id rather than nothing.
        /// </summary>
        public void IdentifyPlayer()
        {
            if (!RequirePlayMode("identify the player")) return;

            TombstackSdk.SetUser(_userId);
            Debug.Log(LOG_PREFIX + "Reports now carry the user id '" + _userId + "'.");
        }

        /// <summary>
        /// Grants telemetry consent. Only ever needed when Require Consent is on in the config, in
        /// which case nothing at all is captured or uploaded until this is called — the single most
        /// common reason a correctly linked project stays silent.
        /// </summary>
        public void GrantConsent()
        {
            if (!RequirePlayMode("grant consent")) return;

            TombstackSdk.SetConsent(true);
            Debug.Log(LOG_PREFIX + "Consent granted for this session.");
        }

        /// <summary>
        /// Sends a session heartbeat immediately rather than waiting for the interval. Heartbeats
        /// are what live CCU, session counts and the crash-free rate are computed from, so this is
        /// the button that makes this project show up as online on the dashboard.
        /// </summary>
        public void SendHeartbeatNow()
        {
            if (!RequirePlayMode("send a heartbeat")) return;

            TombstackSdk.SendHeartbeatNow();
            Debug.Log(LOG_PREFIX + "Sent a heartbeat.");
        }

        /// <summary>
        /// Prints the SDK's own view of itself: initialized or not, where it is sending, whether
        /// consent allows it, and how much is still queued or waiting on disk. The first thing to
        /// read when the dashboard stays empty.
        /// </summary>
        public void LogDiagnostics()
        {
            if (!RequirePlayMode("read diagnostics")) return;

            var d = TombstackSdk.GetDiagnostics();
            Debug.Log(LOG_PREFIX + "Diagnostics" +
                      "\n  Initialized: " + d.Initialized +
                      "\n  Consent granted: " + d.ConsentGranted +
                      "\n  Endpoint: " + (string.IsNullOrEmpty(d.Endpoint) ? "(none)" : d.Endpoint) +
                      "\n  Environment: " + d.Environment +
                      "\n  Queued for upload: " + d.QueuedOutbound +
                      "\n  Persisted offline: " + d.PersistedSidecar +
                      "\n  Seconds since last flush: " + d.LastFlushAgeSeconds +
                      "\n  User metadata keys: " + d.UserMetadataKeyCount);
        }

        // -- Plumbing --------------------------------------------------------

        /// <summary>
        /// The SDK initializes before the first scene loads and does nothing outside Play Mode, so
        /// every button says so rather than firing into a runtime that is not there.
        /// </summary>
        private static bool RequirePlayMode(string what)
        {
            if (Application.isPlaying) return true;
            Debug.LogWarning(LOG_PREFIX + "Enter Play Mode to " + what + " - the SDK only runs there.");
            return false;
        }
    }
}
