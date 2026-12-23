using System;
using AnkleBreaker.Tombstack;
using AnkleBreaker.TombstackForUnity.Installer.Editor;
using UnityEditor;
using UnityEngine;
// Under the AnkleBreaker namespace the bare name "Tombstack" resolves to the SDK's namespace rather
// than its facade class. Outside AnkleBreaker.*, which is where your own scripts live, the class is
// reachable as plain Tombstack with no alias.
using TombstackSdk = AnkleBreaker.Tombstack.Tombstack;

namespace AnkleBreaker.TombstackForUnity.Examples.Editor
{
    /// <summary>
    /// Turns <see cref="TombstackDemo"/> into a panel of buttons: one press per kind of signal the
    /// SDK captures, with the state of the integration above them so a press is never mistaken for
    /// a proof it could not give.
    ///
    /// <para>Three things are checked before anything is offered, because each of them makes every
    /// button below silently useless: Play Mode (the SDK does not run outside it), the project link
    /// (no token, nowhere to send), and Send Exceptions In Editor (off, and automatic capture is
    /// deliberately muted here while manual reports still work). A panel that fired regardless would
    /// send a buyer hunting the dashboard for a report that was never going to arrive.</para>
    /// </summary>
    [CustomEditor(typeof(TombstackDemo))]
    public sealed class TombstackDemoEditor : UnityEditor.Editor
    {
        // The config is an asset the user can edit in another window while this inspector is up, so
        // it is re-read rather than latched — briefly cached because OnInspectorGUI repaints many
        // times a second. Same two seconds TombstackSetupState uses, for the same reason.
        private const double CONFIG_CACHE_SECONDS = 2.0;

        private TombstackConfigSO _config;
        private double _configReadAt = double.NegativeInfinity;

        /// <summary>Live diagnostics only move while the game runs; repainting outside Play Mode
        /// would burn CPU on numbers that cannot change.</summary>
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            var demo = (TombstackDemo)target;

            EditorGUILayout.LabelField("Tombstack integration test", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(
                "Press Play and this scene throws an unhandled exception by itself - that alone " +
                "proves the integration end to end. The buttons below fire every other kind of " +
                "signal, one per press, and each says in the console what it did.",
                EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.LabelField(
                "It is a test fixture: it exists to break things on purpose. Nothing else in the " +
                "asset references it, so deleting the Examples folder removes it completely.",
                EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space();

            DrawState();

            EditorGUILayout.Space();
            DrawDefaultInspector();

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                DrawExceptionButtons(demo);
                DrawReportButtons(demo);
                DrawSessionButtons(demo);
                DrawDangerButtons(demo);
            }
        }

        // -- State -----------------------------------------------------------

        private void DrawState()
        {
            if (!TombstackPlugin.IsInstalled)
            {
                EditorGUILayout.HelpBox(
                    "The Tombstack SDK is not in this project, so this component cannot do anything. " +
                    "Open the Welcome window to install it.", MessageType.Error);
                // Same route the rest of the package uses: it falls back to its own window if the
            // editor assembly carrying the Welcome window failed to compile.
            if (GUILayout.Button("Open the Welcome window")) TombstackDependenciesInstaller.OpenWindow();
                return;
            }

            DrawSetupState();
            DrawEditorCaptureGate();
            DrawRuntimeState();
        }

        /// <summary>
        /// Whether a report fired from here has anywhere to go. Reuses the package's own probe so
        /// this panel can never claim a readiness the Welcome window disagrees with.
        /// </summary>
        private static void DrawSetupState()
        {
            var state = TombstackSetupState.Read();
            if (state.ReadyToReport) return;

            if (state.ConfigHasToken == TombstackSetupAnswer.Yes &&
                state.RuntimeCanLoadConfig == TombstackSetupAnswer.No)
            {
                EditorGUILayout.HelpBox(
                    "This project is linked, but the config asset is not somewhere the game can load " +
                    "it from, so the SDK will never start. The Welcome window has the fix.",
                    MessageType.Warning);
            }
            else if (state.ProjectLinked == TombstackSetupAnswer.No ||
                     state.ConfigHasToken == TombstackSetupAnswer.No)
            {
                EditorGUILayout.HelpBox(
                    "This project is not linked to a game yet, so there is no token and nowhere for a " +
                    "report to go. The buttons below will fire and nothing will reach the dashboard.",
                    MessageType.Warning);
            }
            else
            {
                // Unknown, not No: the SDK could not be asked. Saying "not linked" here would be a
                // guess, and a wrong one sends the user to redo a step they already did.
                return;
            }

            // Same route the rest of the package uses: it falls back to its own window if the
            // editor assembly carrying the Welcome window failed to compile.
            if (GUILayout.Button("Open the Welcome window")) TombstackDependenciesInstaller.OpenWindow();
        }

        /// <summary>
        /// The one config toggle that changes what these buttons prove. With Send Exceptions In
        /// Editor off, an unhandled throw is captured in a build and deliberately dropped here —
        /// which looks exactly like a broken integration from inside the editor.
        /// </summary>
        private void DrawEditorCaptureGate()
        {
            var config = ReadConfig();
            if (config == null) return;

            if (!config.AutoCaptureExceptions)
            {
                EditorGUILayout.HelpBox(
                    "Auto Capture Exceptions is off on the config asset. Thrown and unobserved-Task " +
                    "exceptions are not reported anywhere; Report a caught exception still works.",
                    MessageType.Warning);
            }
            else if (!config.SendExceptionsInEditor)
            {
                EditorGUILayout.HelpBox(
                    "Send Exceptions In Editor is off on the config asset. Automatically captured " +
                    "exceptions are muted while you are in the editor - a build would report them. " +
                    "Report a caught exception is unaffected.",
                    MessageType.Warning);
            }

            if (config.RequireConsent)
            {
                EditorGUILayout.HelpBox(
                    "Require Consent is on. Nothing is captured or uploaded until consent is granted " +
                    "- press Grant consent first.", MessageType.Info);
            }
        }

        /// <summary>What the SDK says about itself right now, so an empty dashboard can be told
        /// apart from an SDK that never started.</summary>
        private static void DrawRuntimeState()
        {
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox(
                    "Not in Play Mode. The SDK initializes before the first scene loads, so the " +
                    "buttons below are disabled until you press Play.", MessageType.Info);
                if (GUILayout.Button("Enter Play Mode")) EditorApplication.isPlaying = true;
                return;
            }

            var d = TombstackSdk.GetDiagnostics();
            if (!d.Initialized)
            {
                EditorGUILayout.HelpBox(
                    "Playing, but the SDK never initialized. Either this project is not linked, or " +
                    "Auto Init On Load is off on the config asset and nothing called Tombstack.Init.",
                    MessageType.Error);
                return;
            }

            EditorGUILayout.HelpBox(
                "SDK running - sending to " + d.Endpoint +
                "\nEnvironment: " + d.Environment + "   Consent: " + (d.ConsentGranted ? "granted" : "denied") +
                "\nQueued: " + d.QueuedOutbound + "   Waiting on disk: " + d.PersistedSidecar,
                MessageType.Info);
        }

        private TombstackConfigSO ReadConfig()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now - _configReadAt < CONFIG_CACHE_SECONDS) return _config;

            _configReadAt = now;
            // Loaded by name, the way the SDK loads it at startup, rather than by asset path: a
            // config outside Resources is one the game would never see either.
            _config = Resources.Load<TombstackConfigSO>("TombstackConfig");
            return _config;
        }

        // -- Buttons ---------------------------------------------------------

        private static void DrawExceptionButtons(TombstackDemo demo)
        {
            EditorGUILayout.LabelField("Exceptions", EditorStyles.boldLabel);

            Button("Throw an unhandled exception",
                "Throws from the game loop next frame with nothing to catch it. The report reaches " +
                "the dashboard within a few seconds, with the session log and breadcrumbs attached.",
                demo.ThrowUnhandledException);

            Button("Report a caught exception",
                "Tombstack.ReportException on an exception the game caught itself. Sends even when " +
                "automatic capture is off.",
                demo.ReportCaughtException);

            Button("Raise an unobserved Task exception",
                "Faults a Task nobody awaits, then forces a collection so the runtime notices. A " +
                "separate capture path, and the one an async game loses exceptions through.",
                demo.ThrowUnobservedTaskException);

            Button("Log an error (breadcrumb only)",
                "A plain Debug.LogError. It becomes a breadcrumb and a session-log line, not a " +
                "report of its own - press this, then throw, to see it attached.",
                demo.LogError);
        }

        private static void DrawReportButtons(TombstackDemo demo)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Player reports and analytics", EditorStyles.boldLabel);

            Button("Send a bug report",
                "Tombstack.ReportBug, as an in-game feedback form would. Carries the breadcrumb " +
                "trail, the session log and a screenshot of the current frame.",
                demo.SendBugReport);

            Button("Track an event",
                "Tombstack.TrackEvent with a couple of properties. Appears under Analytics.",
                demo.TrackEvent);

            Button("Track a metric",
                "Tombstack.TrackMetric - a number charted over time.",
                demo.TrackMetric);

            Button("Add a breadcrumb",
                "Tombstack.AddBreadcrumb. Ships with the next crash or bug report rather than on " +
                "its own.",
                demo.AddBreadcrumb);
        }

        private static void DrawSessionButtons(TombstackDemo demo)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Session", EditorStyles.boldLabel);

            Button("Identify the player",
                "Tombstack.SetUser. Everything reported afterwards carries the id.",
                demo.IdentifyPlayer);

            Button("Grant consent",
                "Tombstack.SetConsent(true). Only needed when Require Consent is on, in which case " +
                "nothing is captured at all until it is.",
                demo.GrantConsent);

            Button("Send a heartbeat now",
                "Tombstack.SendHeartbeatNow. Heartbeats are what live CCU, session counts and the " +
                "crash-free rate are computed from.",
                demo.SendHeartbeatNow);

            Button("Log diagnostics to the console",
                "The SDK's own view of itself: initialized, endpoint, consent, queue depth. The " +
                "first thing to read when the dashboard stays empty.",
                demo.LogDiagnostics);
        }

        /// <summary>
        /// The two that cost something to press. Both are real tests — the app-hang watchdog and the
        /// unclean-shutdown detector have no other trigger — but one freezes the editor and the
        /// other terminates it, so neither fires without saying so first.
        /// </summary>
        private static void DrawDangerButtons(TombstackDemo demo)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("These interrupt the editor", EditorStyles.boldLabel);

            Button("Hang the main thread",
                "Blocks the main thread past the app-hang threshold. Unity is frozen for the whole " +
                "duration, then reports a tmb.app_hang event.",
                () =>
                {
                    if (EditorUtility.DisplayDialog("Hang the main thread?",
                            "Unity will be completely frozen for the number of seconds set above, " +
                            "then report a tmb.app_hang event once it recovers.",
                            "Freeze it", "Cancel"))
                    {
                        demo.HangMainThread();
                    }
                });

            Button("Force a crash",
                "Terminates the process the way a native crash does. Not reported as it happens - " +
                "the next launch finds the session marker and reports the unclean shutdown.",
                () =>
                {
                    if (EditorUtility.DisplayDialog("Force a crash?",
                            "Unity will terminate immediately. Anything unsaved is lost.\n\n" +
                            "The crash itself is not reported - there is no native crash handler " +
                            "yet. It is the NEXT launch that reports the previous session as an " +
                            "unclean shutdown, with its log preserved. Enter Play Mode again " +
                            "afterwards to send it.",
                            "Crash Unity", "Cancel"))
                    {
                        demo.ForceCrash();
                    }
                });
        }

        private static void Button(string label, string tooltip, Action run)
        {
            if (GUILayout.Button(new GUIContent(label, tooltip))) run();
        }
    }
}
