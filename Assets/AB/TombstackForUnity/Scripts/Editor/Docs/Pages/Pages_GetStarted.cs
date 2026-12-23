using System.Collections.Generic;
using AnkleBreaker.TombstackForUnity.Installer.Editor;
using UnityEngine.UIElements;

namespace AnkleBreaker.TombstackForUnity.Editor.Docs
{
    /// <summary>"Get Started" tab — welcome, quick start, guided tour, installation. Written for
    /// someone who has just imported the asset and has no SDK in the project yet.</summary>
    internal static class Pages_GetStarted
    {
        public static void Register(List<DocPage> pages)
        {
            pages.Add(new DocPage
            {
                Id = "welcome", Tab = DocRegistry.TAB_START, Order = 0,
                Title = "Welcome",
                SearchText = "welcome what is tombstack overview intro crash reporting telemetry " +
                             "exceptions analytics free ccu dashboard anklebreaker",
                Build = BuildWelcome,
            });
            pages.Add(new DocPage
            {
                Id = "requirements", Tab = DocRegistry.TAB_START, Order = 5,
                Title = "Requirements and limitations",
                SearchText = "requirements limitations limits what you need unity 6 6000 git path " +
                             "account network not covered native crash core seh signal minidump " +
                             "unreal roadmap breadcrumb categories editor only build size unmanaged " +
                             "copy offline rate limit does not do",
                Build = BuildRequirements,
            });
            pages.Add(new DocPage
            {
                Id = "quick-start", Tab = DocRegistry.TAB_START, Order = 10,
                Title = "Quick Start (5 minutes)",
                SearchText = "quick start first setup five minutes install sign in link project " +
                             "smoke test play mode token config asset resources create a game " +
                             "new game dashboard studio no games empty dropdown demo scene prove",
                Build = BuildQuickStart,
            });
            pages.Add(new DocPage
            {
                Id = "demo-scene", Tab = DocRegistry.TAB_START, Order = 15,
                Title = "The demo scene",
                SearchText = "demo scene test integration prove it works buttons inspector " +
                             "gameobject component throw exception crash bug report event " +
                             "breadcrumb metric heartbeat consent diagnostics app hang force crash " +
                             "smoke test examples delete remove build unity event",
                Build = BuildDemoScene,
            });
            pages.Add(new DocPage
            {
                Id = "guided-tour", Tab = DocRegistry.TAB_START, Order = 20,
                Title = "Guided Tour",
                SearchText = "guided tour onboarding steps checklist walkthrough hub sign in " +
                             "project settings breadcrumbs bug report",
                Build = BuildTour,
            });
            pages.Add(new DocPage
            {
                Id = "installation", Tab = DocRegistry.TAB_START, Order = 30,
                Title = "Installation",
                SearchText = "installation install package manager git url upm tarball tgz " +
                             "requirements unity 6 6000 il2cpp mono pinned tag remove uninstall",
                Build = BuildInstallation,
            });
        }

        private static void BuildWelcome(VisualElement host)
        {
            DocUI.H1(host, "Welcome to Tombstack For Unity");
            DocUI.Callout(host, "info",
                "<b>Tombstack is an online service, operated by AnkleBreaker Studio — not by " +
                "Unity.</b> This asset is free and the SDK is free and MIT licensed; the service " +
                "is free under " + TombstackPlugin.FreeTierCcu + " peak concurrent players, and " +
                "billed on your monthly peak CCU above that. " +
                DocUI.Link("Pricing", "url:" + TombstackPlugin.PricingUrl) + " · " +
                DocUI.Link("Terms of Service", "url:" + TombstackPlugin.TermsUrl) + " · " +
                DocUI.Link("Privacy Policy", "url:" + TombstackPlugin.PrivacyUrl) + "\n\n" +
                "No API key ships with this asset: your SDK token is issued by the dashboard when " +
                "you link your project, and is written into your project. Collection is opt-in and " +
                "revocable — with <b>Require Consent</b> enabled nothing is captured, queued or " +
                "sent until your game calls <b>SetConsent(true)</b>, and a player can withdraw it " +
                "at any time.");
            DocUI.Para(host,
                "This asset is the front door to the <b>Tombstack SDK</b> — crash, exception and " +
                "session telemetry built by game developers, for game developers. It catches what " +
                "your players hit and puts it on a dashboard, so you fix bugs before they turn " +
                "into reviews.");
            DocUI.Bullets(host,
                "<b>Install in one click</b> — no Package Manager git URL to copy by hand.",
                "<b>Pinned to a version</b> — the copy you get is a published tag, not whatever the " +
                "default branch happened to be that day.",
                "<b>Stays current</b> — this asset watches the SDK repository and tells you once, " +
                "never twice, per version.",
                "<b>Documented in-editor</b> — this window, searchable, with buttons that do the " +
                "thing they describe.");

            DocUI.Divider(host);
            DocUI.H2(host, "What the SDK does once it is running");
            DocUI.Para(host,
                "Autonomous after setup. You do not write a reporting layer; you link the project " +
                "and it reports.");
            DocUI.Table(host,
                ("Exceptions", "Unhandled exceptions on <b>any</b> thread, unobserved Task " +
                               "exceptions and AppDomain failures, deduplicated by signature."),
                ("Session log", "A rolling ~512 KB log uploaded alongside each crash and bug report."),
                ("Hard crashes", "A session marker detects an unclean shutdown — an OOM kill, a " +
                                 "hard crash — and reports it on the next launch."),
                ("Breadcrumbs", "A rolling ring of the last events before the failure."),
                ("Heartbeats", "Live concurrent users, sessions and crash-free rate."),
                ("Performance", "Per-heartbeat frame statistics and a watchdog for app hangs."),
                ("Bug reports", "In-game player reports, with a screenshot attached."),
                ("Offline", "A write-ahead queue retries what could not be sent, across launches."));

            DocUI.Divider(host);
            DocUI.H2(host, "Two things, kept apart");
            DocUI.Table(host,
                ("The SDK", "Free and MIT licensed, in the " +
                            DocUI.Link("public repository", "url:" + TombstackPlugin.RepositoryUrl) +
                            ". This asset installs and updates it."),
                ("The service", "The dashboard your reports land on. Free under " +
                                TombstackPlugin.FreeTierCcu + " peak concurrent users, no card " +
                                "required. " + DocUI.Link("tombstack.com", "url:" + TombstackPlugin.WebsiteUrl)));

            DocUI.Callout(host, "tip",
                "New here? Read " +
                DocUI.Link("Requirements and limitations", "page:requirements") +
                " first — one page, and it tells you what Tombstack does <i>not</i> cover yet. Then " +
                DocUI.Link("Quick Start", "page:quick-start") + ", which is five minutes end to end.");

            DocUI.Actions(host,
                ("Requirements and limitations", "page:requirements"),
                ("Quick Start", "page:quick-start"),
                ("Open the Welcome window", "action:open-welcome"),
                ("Tombstack website", "url:" + TombstackPlugin.WebsiteUrl));
        }

        private static void BuildRequirements(VisualElement host)
        {
            DocUI.H1(host, "Requirements and limitations");
            DocUI.Para(host,
                "The page that decides whether Tombstack fits your project. It is deliberately the " +
                "second thing in this manual rather than the last — finding out what is not covered " +
                "after you have shipped is the expensive way to learn it.");

            DocUI.H2(host, "What you need");
            DocUI.Table(host,
                ("Unity", "<b>" + TombstackPlugin.MinimumUnityVersion + " or newer</b>, Mono or " +
                          "IL2CPP. This editor is <b>" + UnityEngine.Application.unityVersion +
                          "</b>. This asset imports on older editors so it can tell you that; " +
                          "nothing installs there."),
                ("git", "On the PATH, because Unity resolves git packages with the git command line. " +
                        "The " + DocUI.Link("tarball route", "page:installation") + " needs none."),
                ("An account", "Free under " + TombstackPlugin.FreeTierCcu + " peak concurrent " +
                               "users, no card required."),
                ("Network", "Reports go to tombstack.com, or to your own tenant if you override the " +
                            "base URL. A player with no connection is queued, not dropped."));

            DocUI.H2(host, "What is covered");
            DocUI.Bullets(host,
                "Unhandled exceptions on <b>every</b> thread, unobserved Tasks and AppDomain failures.",
                "Sessions that died without a clean exit — reported on the next launch, with the log.",
                "A rolling session log, breadcrumbs, and an optional screenshot.",
                "Heartbeats: live concurrent users, session counts, crash-free rate.",
                "Frame statistics and a watchdog for app hangs.",
                "Player-filed bug reports, and an offline queue that survives relaunches.");

            DocUI.Divider(host);
            DocUI.H2(host, "What is not covered yet");
            DocUI.Callout(host, "warn",
                "<b>There is no native crash core.</b> No Windows SEH handler, no POSIX signal " +
                "handler, no Mach exception ports, no on-disk minidumps. A crash that never reaches " +
                "managed code — an engine-level segfault, an OOM kill — is detected on the " +
                "<i>next</i> launch through the unclean-shutdown marker. You learn that the session " +
                "died and get its log; you do not get the faulting frame. It is on the roadmap.");
            DocUI.Bullets(host,
                "<b>Breadcrumb categories</b> currently fold into the message as a <b>[category]</b> " +
                "prefix instead of being a field you can filter on.",
                "<b>Unreal Engine</b> is on the roadmap. The " +
                DocUI.Link("native C / C++ SDK", "url:" + TombstackPlugin.NativeSdkUrl) +
                " is a separate repository today.",
                "<b>The consent prompt is yours.</b> The SDK gates capture behind " +
                "<b>SetConsent</b>; it never asks the player anything on your behalf. See " +
                DocUI.Link("Privacy and consent", "page:privacy-consent") + ".");

            DocUI.Divider(host);
            DocUI.H2(host, "What this asset itself does not do");
            DocUI.Para(host,
                "Worth separating from the SDK's limits: this asset is the installer and the manual, " +
                "not a layer over the SDK.");
            DocUI.Table(host,
                ("Nothing at runtime but the demo", "The installer, CLICKME and this " +
                                       "manual are editor-only. The demo component under " +
                                       "<b>Examples/</b> is the one script that compiles into a " +
                                       "build; delete the folder and your build contains the SDK " +
                                       "and not one byte of this asset."),
                ("No configuring for you", "Signing in and linking happen in the SDK's own windows. " +
                                           "This asset routes you there and tells you when they are " +
                                           "done — it does not stand in for them."),
                ("No version for a loose copy", "An SDK copied into <b>Assets/</b> rather than " +
                                                "installed carries no version Unity can read, so " +
                                                "update checks report <i>unmanaged copy</i> instead " +
                                                "of guessing."),
                ("No update check offline", "The check reads the SDK repository's tags over the " +
                                            "GitHub API — 60 unauthenticated calls an hour per IP, " +
                                            "so answers are cached for six hours. It failing changes " +
                                            "nothing about the SDK you already have."),
                ("No support for the service", "Dashboard, pricing and account questions belong on " +
                                               DocUI.Link("tombstack.com", "url:" + TombstackPlugin.WebsiteUrl) +
                                               ". Bugs in the SDK belong in its " +
                                               DocUI.Link("issue tracker", "url:" + TombstackPlugin.IssuesUrl) + "."));

            DocUI.Callout(host, "tip",
                "Still a fit? " + DocUI.Link("Quick Start", "page:quick-start") +
                " is five minutes end to end. The full numbers — buffer sizes, dedupe windows, " +
                "thresholds — are on " + DocUI.Link("Limits, platforms and pricing", "page:limits") + ".");

            DocUI.Actions(host,
                ("Quick Start", "page:quick-start"),
                ("Limits and pricing", "page:limits"),
                ("Installation", "page:installation"));
        }

        private static void BuildQuickStart(VisualElement host)
        {
            DocUI.H1(host, "Quick Start — reporting in 5 minutes");

            DocUI.Callout(host, "info",
                "The SDK requires <b>Unity " + TombstackPlugin.MinimumUnityVersion + " or newer</b> " +
                "and supports both Mono and IL2CPP. This editor is <b>" +
                UnityEngine.Application.unityVersion + "</b>.");

            DocUI.H2(host, "1. Install the SDK");
            DocUI.Para(host,
                "Press <b>Install now</b> below, or use <b>Tools > AnkleBreaker > Tombstack For Unity > " +
                "Install or Update SDK</b>. Unity adds <b>" + TombstackPlugin.PackageId +
                "</b> through Package Manager, pinned to the newest published version, then recompiles.");
            DocUI.Actions(host, ("Install now", "action:install-sdk"));

            DocUI.H2(host, "2. Sign in");
            DocUI.Para(host,
                "<b>Window > Tombstack > Sign In</b>. Your editor token is stored per-user in " +
                "EditorPrefs, so it never reaches version control. No account? Create one on the " +
                "website — it is free under " + TombstackPlugin.FreeTierCcu + " peak CCU.");
            DocUI.Actions(host,
                ("Open Sign In", "action:open-signin"),
                ("Create an account", "url:" + TombstackPlugin.WebsiteUrl));

            DocUI.H2(host, "3. Link this project");
            DocUI.Para(host,
                "Linking binds this Unity project to a <b>game</b> on your Tombstack dashboard. The " +
                "Hub can only pick a game that already exists — it cannot create one — so you are in " +
                "one of two situations:");
            DocUI.Bullets(host,
                "<b>Link an existing game</b> — <b>Window > Tombstack > Hub</b>, <b>Connection</b> " +
                "tab: pick your studio and your game, then press <b>LINK THIS PROJECT</b>.",
                "<b>Create a new one</b> — games are created on the dashboard, under <b>Games > New " +
                "game</b> (a name and an engine). Signing up gave you a studio, not a game, so on a " +
                "fresh account this is the branch you are in and the Hub's dropdown reads " +
                "<b>— no games —</b> until you have been. Come back afterwards and it is in the " +
                "list, behind <b>REFRESH</b> if it is not.");
            DocUI.Actions(host,
                ("Create a game on the dashboard", "url:" + TombstackPlugin.GamesUrl),
                ("Open the Hub", "action:open-hub"));
            DocUI.Para(host,
                "Either way it is the <b>LINK THIS PROJECT</b> press that issues the SDK token (<b>" +
                TombstackPlugin.TokenPrefix + "…</b>) and writes the config asset into a " +
                "<b>Resources/</b> folder.");
            DocUI.Callout(host, "tip",
                "That config asset is what makes the SDK <b>zero-code</b>: it boots itself from " +
                "<b>Resources/TombstackConfig</b> on load, so nothing in your game has to call Init. " +
                "Only reach for " + DocUI.Link("manual initialization", "page:scripting-basics") +
                " when the token has to come from somewhere else.");
            DocUI.Para(host,
                "The status line of " + DocUI.Link("CLICKME", "asset:Assets/AB/TombstackForUnity/CLICKME.asset") +
                " says so once this worked — it checks the link, the token, and that a built game " +
                "would actually load that asset, which are three different things.");

            DocUI.H2(host, "4. Prove it works");
            DocUI.Para(host,
                "Open the demo scene and press <b>Play</b>. A second later it throws an unhandled " +
                "exception on its own — that is the whole test. The scene's one GameObject also " +
                "carries an Inspector button for every other signal the SDK captures — a caught " +
                "exception, a bug report, an event, a breadcrumb — so nothing has to be written " +
                "into your own code to test something that is not about your code.");
            DocUI.Actions(host,
                ("Open the demo scene", "action:open-demo-scene"),
                ("What each button does", "page:demo-scene"));
            DocUI.Para(host,
                "The throw, and anything else you fire, should reach your dashboard within a few " +
                "seconds, with the session log and the breadcrumb trail attached.");
            DocUI.Para(host,
                "Nothing on the dashboard? Check the project is linked and that at least one " +
                "session has been reported — " + DocUI.Link("Troubleshooting", "page:troubleshooting") +
                " walks the usual causes.");

            DocUI.Divider(host);
            DocUI.H2(host, "Then what?");
            DocUI.Para(host,
                "Nothing, if you only want crashes: the SDK is autonomous from here. When you do " +
                "want more, the calls are one-liners — identify the player, drop breadcrumbs, track " +
                "events, let players file bugs.");
            DocUI.Code(host,
                "using AnkleBreaker.Tombstack;\n\n" +
                "Tombstack.SetUser(\"user-123\");\n" +
                "Tombstack.AddBreadcrumb(\"Entered the boss arena\");\n" +
                "Tombstack.TrackEvent(\"level_complete\");\n" +
                "Tombstack.ReportBug(\"The door will not open\");");

            DocUI.Actions(host,
                ("Next: Guided Tour", "page:guided-tour"),
                ("Scripting basics", "page:scripting-basics"),
                ("Privacy and consent", "page:privacy-consent"));
        }

        /// <summary>
        /// The page behind the demo scene's buttons. Its real job is to stop a press being read as a
        /// verdict it cannot give: three of these signals never appear as an entry of their own, and
        /// one of them is only reported on the launch after the one that fired it.
        /// </summary>
        private static void BuildDemoScene(VisualElement host)
        {
            DocUI.H1(host, "The demo scene");
            DocUI.Para(host,
                "One scene, one GameObject, one component: <b>Tombstack Demo</b>. Press <b>Play</b> " +
                "and it throws an unhandled exception by itself; its Inspector has a button per kind " +
                "of signal the SDK captures for everything else. The integration can be proved " +
                "without writing anything — and the component is the sample code for all of it, " +
                "one call per method.");
            DocUI.Actions(host,
                ("Open the demo scene", "action:open-demo-scene"),
                ("Open the Welcome window", "action:open-welcome"));

            DocUI.H2(host, "Three things have to be true first");
            DocUI.Bullets(host,
                "<b>The SDK is installed.</b> The component compiles only when it is, so without " +
                "the SDK the scene opens on a missing script rather than a panel of buttons.",
                "<b>This project is linked.</b> No token means no destination: the buttons fire and " +
                "nothing arrives. See " +
                DocUI.Link("Accounts, linking and tokens", "page:linking") + ".",
                "<b>You are in Play Mode.</b> The SDK initializes before the first scene loads and " +
                "does nothing in the editor otherwise, so the buttons stay disabled until you press " +
                "Play.");
            DocUI.Para(host,
                "The Inspector checks all three itself and names the one that is missing, so a " +
                "silent dashboard never has to be guessed at. It also reads the config asset: with " +
                "<b>Send Exceptions In Editor</b> off, automatic capture is deliberately muted in " +
                "the editor and it says so rather than letting you conclude the integration is " +
                "broken.");

            DocUI.H2(host, "The throw on Play");
            DocUI.Para(host,
                "<b>Throw On Start</b> is on: a second after the scene starts playing, the component " +
                "throws an unhandled exception with nothing to catch it. That is the one signal worth " +
                "firing automatically — it is the case a crash reporter exists for — and it " +
                "makes pressing Play the entire test.");
            DocUI.Para(host,
                "It is <b>skipped</b>, with the reason named in the console, whenever that exception " +
                "would not be captured: consent not granted, <b>Auto Capture Exceptions</b> off, or " +
                "<b>Send Exceptions In Editor</b> off. A red exception that reaches no dashboard " +
                "looks like a broken integration rather than a proof of one, so the console says " +
                "which setting silenced it instead of leaving you to guess.");
            DocUI.Para(host,
                "Turn it off on the component when you would rather drive everything by hand — " +
                "the <b>Throw an unhandled exception</b> button fires exactly the same thing.");

            DocUI.H2(host, "Exceptions");
            DocUI.Table(host,
                ("Throw an unhandled exception",
                    "Throws from the game loop with nothing to catch it — the case automatic " +
                    "capture exists for. Reaches the dashboard in a few seconds with the session " +
                    "log and breadcrumbs attached. The same throw <b>Throw On Start</b> fires for " +
                    "you, on demand."),
                ("Report a caught exception",
                    "<b>Tombstack.ReportException</b> on something the game caught itself. Sends " +
                    "even with automatic capture off, which makes it the button that still works " +
                    "when the one above is muted."),
                ("Raise an unobserved Task exception",
                    "Faults a <b>Task</b> nobody awaits, then forces a collection so the runtime " +
                    "notices. A separate capture path, and the one an async game loses exceptions " +
                    "through."),
                ("Log an error (breadcrumb only)",
                    "A plain <b>Debug.LogError</b>. It does not become a report: every non-exception " +
                    "log line becomes a breadcrumb and a session-log line. Press it, then throw, and " +
                    "you will find it attached to the crash."));

            DocUI.H2(host, "Player reports and analytics");
            DocUI.Table(host,
                ("Send a bug report",
                    "<b>Tombstack.ReportBug</b>, as an in-game feedback form would. Carries the " +
                    "breadcrumb trail, the session log and a screenshot of the current frame. " +
                    "Persisted to disk until delivered."),
                ("Track an event",
                    "<b>Tombstack.TrackEvent</b> with a couple of properties. Appears under " +
                    "Analytics rather than with the crashes."),
                ("Track a metric", "<b>Tombstack.TrackMetric</b> — a number charted over time."),
                ("Add a breadcrumb",
                    "<b>Tombstack.AddBreadcrumb</b>. Ships with the next crash or bug report rather " +
                    "than on its own, so pressing it alone shows nothing anywhere."));

            DocUI.H2(host, "Session");
            DocUI.Table(host,
                ("Identify the player",
                    "<b>Tombstack.SetUser</b>. Everything reported afterwards carries the id."),
                ("Grant consent",
                    "<b>Tombstack.SetConsent(true)</b>. Only needed when <b>Require Consent</b> is " +
                    "on, in which case nothing at all is captured until it is — the most common " +
                    "reason a correctly linked project stays silent. See " +
                    DocUI.Link("Privacy and consent", "page:privacy-consent") + "."),
                ("Send a heartbeat now",
                    "<b>Tombstack.SendHeartbeatNow</b>. Heartbeats are what live CCU, session counts " +
                    "and the crash-free rate are computed from, so this is the button that makes " +
                    "the project show as online."),
                ("Log diagnostics to the console",
                    "The SDK's own view of itself: initialized, endpoint, consent, queue depth. The " +
                    "first thing to read when the dashboard stays empty."));

            DocUI.H2(host, "The two that interrupt the editor");
            DocUI.Para(host,
                "Both are real tests — the app-hang watchdog and the unclean-shutdown detector have " +
                "no other trigger — and both ask for confirmation before they fire.");
            DocUI.Table(host,
                ("Hang the main thread",
                    "Blocks the main thread for the number of seconds set on the component. Unity is " +
                    "frozen for the whole duration, then a <b>tmb.app_hang</b> analytics event is " +
                    "reported once it recovers, above the threshold on the config asset."),
                ("Force a crash",
                    "Terminates the process the way a native crash does. <b>Unity closes " +
                    "immediately and unsaved work is lost.</b>"));
            DocUI.Callout(host, "warn",
                "A forced crash is not reported as it happens — there is no native crash handler " +
                "yet. The session marker left on disk is found un-cleared on the <b>next</b> launch, " +
                "and the previous session is reported then as an unclean shutdown with its log " +
                "preserved. So: crash, reopen the project, enter Play Mode once, and it appears. " +
                "See " + DocUI.Link("Limits and platforms", "page:limits") + ".");

            DocUI.H2(host, "Testing a build");
            DocUI.Para(host,
                "An Inspector does not exist in a player, and a forced crash is the one signal an " +
                "editor cannot test honestly. Every method on the component is public and takes no " +
                "arguments for that reason: wire a UI Button's <b>OnClick</b> to it, build, and the " +
                "same buttons work in the shipped executable.");

            DocUI.H2(host, "Deleting it");
            DocUI.Para(host,
                "The demo is the only runtime script this asset ships. Nothing else references it, " +
                "so deleting the <b>Examples</b> folder removes it completely and leaves the rest of " +
                "the asset — installer, CLICKME, this manual — editor-only.");

            DocUI.Actions(host,
                ("Open the demo scene", "action:open-demo-scene"),
                ("Troubleshooting", "page:troubleshooting"),
                ("Scripting basics", "page:scripting-basics"));
        }

        private static void BuildTour(VisualElement host)
        {
            DocUI.H1(host, "Guided Tour");
            DocUI.Para(host,
                "Hands-on steps through everything this asset and the SDK give you. Check each one " +
                "off as you go — the checkmarks are remembered on this machine.");

            DocUI.TourStep(host, 1, "Install the SDK",
                "Press the button below. Watch the console for the Package Manager result once " +
                "Unity finishes recompiling.",
                "Install the SDK", "action:install-sdk");

            DocUI.TourStep(host, 2, "Meet CLICKME",
                "Select CLICKME at the package root. With the SDK installed, its status line says which " +
                "version is installed, whether the project is linked and whether a build would find " +
                "its config; its Welcome guide, which ships with the SDK, lists the next steps.",
                "Select CLICKME", "asset:Assets/AB/TombstackForUnity/CLICKME.asset");

            DocUI.TourStep(host, 3, "Sign in",
                "Your account, stored per-user in EditorPrefs. Signing in is what lets the Hub list " +
                "the studios and games you can link this project to.",
                "Open Sign In", "action:open-signin");

            DocUI.TourStep(host, 4, "Link the project in the Hub",
                "The Hub's <b>Connection</b> tab links this Unity project to a game on your " +
                "dashboard and issues the SDK token. It can only pick a game that already exists, so " +
                "if the dropdown reads <b>— no games —</b>, " +
                DocUI.Link("create one on the dashboard", "url:" + TombstackPlugin.GamesUrl) +
                " first (<b>Games > New game</b>) and come back. The Hub's other tabs show live " +
                "crash metrics and 30-day trends without leaving the editor.",
                "Open the Hub", "action:open-hub");

            DocUI.TourStep(host, 5, "Look at Project Settings",
                "<b>Edit > Project Settings > Tombstack</b> carries the endpoint override, the " +
                "heartbeat interval, the environment label and the consent default — plus sign-out " +
                "and unlink. See " + DocUI.Link("Configuration", "page:configuration") + ".",
                "Open Project Settings", "action:open-project-settings");

            DocUI.TourStep(host, 6, "Fire something",
                "Open the demo scene and press <b>Play</b>. It throws an unhandled exception on its " +
                "own, and its Inspector has a button for every other signal. This is the step that " +
                "proves the whole path end to end — SDK, token, network, dashboard — rather than " +
                "any one part of it. " + DocUI.Link("What each button does", "page:demo-scene") + ".",
                "Open the demo scene", "action:open-demo-scene");

            DocUI.TourStep(host, 7, "Run an update check",
                "This asset caches the answer for six hours so it never burns the GitHub API rate " +
                "limit. This button forces a fresh check right now.",
                "Check for updates", "action:check-updates");

            DocUI.Callout(host, "tip",
                "Done with the tour? " + DocUI.Link("How it works", "page:how-it-works") +
                " explains what is captured and when, " +
                DocUI.Link("Privacy and consent", "page:privacy-consent") +
                " covers the GDPR story, and " +
                DocUI.Link("Scripting", "page:scripting-basics") +
                " gets you past crash-only reporting.");
        }

        private static void BuildInstallation(VisualElement host)
        {
            DocUI.H1(host, "Installation");

            DocUI.H2(host, "Requirements");
            DocUI.Table(host,
                ("Unity", TombstackPlugin.MinimumUnityVersion + " or newer. The SDK declares it in " +
                          "its package.json, so Package Manager refuses older editors outright."),
                ("Scripting backend", "Mono and IL2CPP both supported. The SDK is AOT-safe: no " +
                                      "dynamic codegen, no reflection-based serialization beyond JsonUtility."),
                ("git", "On the PATH — Unity uses it to resolve a git package. Not needed for the " +
                        "tarball route below."),
                ("Account", "Free under " + TombstackPlugin.FreeTierCcu + " peak concurrent users, " +
                            "no card required."));

            DocUI.Callout(host, "warn",
                "This asset itself imports and opens on older editors on purpose — being able to " +
                "tell you <i>why</i> nothing will install beats failing to import at all. The " +
                "install button is disabled below Unity " + TombstackPlugin.MinimumUnityVersion + ".");

            DocUI.H2(host, "Installing from this asset");
            DocUI.Para(host,
                "The <b>Install the SDK</b> button resolves the newest published tag and adds the " +
                "repository at it — for v0.19.1 it would add:");
            DocUI.Code(host, TombstackPlugin.GitUrl + "#v0.19.1");
            DocUI.Para(host,
                "Pinning the tag is deliberate. Unity records the resolved commit of a git " +
                "dependency in <b>packages-lock.json</b> and keeps honouring it, so re-adding the " +
                "bare repository URL does nothing at all. Changing the tag is what makes an update " +
                "actually resolve — and it leaves your project on a version a teammate can reproduce.");

            DocUI.H2(host, "Installing by hand");
            DocUI.H3(host, "Git URL");
            DocUI.Para(host,
                "<b>Window > Package Manager > + > Add package from git URL</b>, then paste:");
            DocUI.Code(host, TombstackPlugin.GitUrl + "#v0.19.1");
            DocUI.Callout(host, "info",
                "Without a <b>#tag</b> suffix you track the repository's default branch. Fine for " +
                "trying things out, but this asset cannot then tell you which version you are on.");

            DocUI.H3(host, "Tarball");
            DocUI.Para(host,
                "No git on the machine? The download page publishes a <b>.tgz</b>, which " +
                "<b>Package Manager > + > Add package from tarball</b> accepts directly. The " +
                "tarball sometimes runs slightly ahead of the git tags — if this asset then reports " +
                "you as \"ahead of the tags\", that is why, and it is nothing to fix.");
            DocUI.Actions(host, ("Open the download page", "url:" + TombstackPlugin.DownloadUrl));

            DocUI.H3(host, "Manually, into Packages/");
            DocUI.Para(host,
                "Copying the repository into your project's <b>Packages/</b> folder works too. This " +
                "asset still detects it — it probes the loaded assembly, not just the package list — " +
                "but a copy dropped into <b>Assets/</b> carries no version Unity can read, so update " +
                "checks report \"unmanaged copy\" instead of guessing.");

            DocUI.H2(host, "Removing the SDK");
            DocUI.Para(host,
                "Remove <b>" + TombstackPlugin.PackageId + "</b> from Package Manager like any other " +
                "package. This asset keeps working — it will simply offer to install it again.");
            DocUI.Actions(host,
                ("Open Package Manager", "action:open-package-manager"),
                ("Install the SDK", "action:install-sdk"),
                ("Next: How it works", "page:how-it-works"));
        }
    }
}
