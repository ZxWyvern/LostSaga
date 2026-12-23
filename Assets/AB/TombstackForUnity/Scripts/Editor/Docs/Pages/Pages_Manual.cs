using System.Collections.Generic;
using AnkleBreaker.TombstackForUnity.Installer.Editor;
using UnityEngine.UIElements;

namespace AnkleBreaker.TombstackForUnity.Editor.Docs
{
    /// <summary>"Manual" tab — what the SDK does, how the project gets linked, what can be
    /// configured, what leaves the device, how updates work, and what to do when they do not.</summary>
    internal static class Pages_Manual
    {
        public static void Register(List<DocPage> pages)
        {
            pages.Add(new DocPage
            {
                Id = "how-it-works", Tab = DocRegistry.TAB_MANUAL, Order = 0,
                Title = "How it works",
                SearchText = "how it works automatic capture exceptions threads task appdomain " +
                             "dedupe signature session log unclean shutdown heartbeat frame stats " +
                             "app hang watchdog offline queue batching screenshots",
                Build = BuildHowItWorks,
            });
            pages.Add(new DocPage
            {
                Id = "linking", Tab = DocRegistry.TAB_MANUAL, Order = 10,
                Title = "Accounts, linking and tokens",
                SearchText = "sign in account link project hub connection studio game sdk token " +
                             "tmb editor token editorprefs version control config asset resources unlink " +
                             "create a game new game dashboard no games empty dropdown refresh",
                Build = BuildLinking,
            });
            pages.Add(new DocPage
            {
                Id = "configuration", Tab = DocRegistry.TAB_MANUAL, Order = 20,
                Title = "Configuration",
                SearchText = "configuration config asset toggles project settings base url endpoint " +
                             "heartbeat interval environment production staging require consent " +
                             "screenshot capture toggles",
                Build = BuildConfiguration,
            });
            pages.Add(new DocPage
            {
                Id = "privacy-consent", Tab = DocRegistry.TAB_MANUAL, Order = 30,
                Title = "Privacy and consent",
                SearchText = "privacy consent gdpr require consent setconsent device identity dev " +
                             "salted anonymous unlinkable setuser prioruserid log pull gated data",
                Build = BuildPrivacy,
            });
            pages.Add(new DocPage
            {
                Id = "updating", Tab = DocRegistry.TAB_MANUAL, Order = 40,
                Title = "Updates and version pinning",
                SearchText = "update version pinning tag release packages-lock resolve notification " +
                             "cache six hours rate limit ahead tarball changelog",
                Build = BuildUpdating,
            });
            pages.Add(new DocPage
            {
                Id = "troubleshooting", Tab = DocRegistry.TAB_MANUAL, Order = 50,
                Title = "Troubleshooting",
                SearchText = "troubleshooting problem error wrong email password too many attempts " +
                             "rate limit could not reach dashboard empty git not found path " +
                             "compile error nothing installs unity version no games game dropdown " +
                             "empty cannot link create a game new game refresh wrong studio",
                Build = BuildTroubleshooting,
            });
        }

        private static void BuildHowItWorks(VisualElement host)
        {
            DocUI.H1(host, "How it works");
            DocUI.Para(host,
                "Everything below runs on its own once the project is linked. There is no reporting " +
                "loop to write and no per-scene component to place.");

            DocUI.H2(host, "Exceptions");
            DocUI.Bullets(host,
                "<b>Every thread.</b> Unhandled exceptions are caught through the threaded log " +
                "callback, not just the main thread's.",
                "<b>Tasks too.</b> Unobserved <b>Task</b> exceptions and AppDomain failures are " +
                "captured, the latter persisted so they survive the process dying.",
                "<b>Deduplicated.</b> A SHA-256 signature over the message and the normalized stack " +
                "frames collapses identical failures: one report per 60 seconds, with the repeats " +
                "recorded as counter breadcrumbs rather than as a flood.");
            DocUI.Callout(host, "info",
                "Reporting never throws into your game. Internal failures log once with a " +
                "<b>[Tombstack]</b> prefix and stop there.");

            DocUI.H2(host, "The session log");
            DocUI.Para(host,
                "A rolling ~512 KB file, flushed off-thread every few seconds, uploaded to a " +
                "presigned URL once a crash or bug report is confirmed. It is the difference between " +
                "a stack trace and knowing what the player was doing.");

            DocUI.H2(host, "Crashes that leave no exception");
            DocUI.Para(host,
                "An OOM kill or a hard native crash never reaches managed code, so nothing can be " +
                "reported at the time. The SDK writes a session marker on start and clears it on a " +
                "clean exit; a marker still present on the <b>next</b> launch means the last session " +
                "died badly, and it is reported then, together with the previous session's log.");
            DocUI.Callout(host, "warn",
                "A native crash core — Windows SEH, POSIX signals, Mach exceptions, on-disk " +
                "minidumps — is on the roadmap and not shipped yet. Until it lands, unclean-shutdown " +
                "detection is what covers this class of failure.");

            DocUI.H2(host, "Context around the failure");
            DocUI.Table(host,
                ("Breadcrumbs", "A rolling ring of the last entries, attached to each report. Scene " +
                                "changes can be crumbed automatically; the rest you add where it matters."),
                ("Screenshots", "Captured at end of frame and downscaled. On by default for player " +
                                "bug reports, opt-in for exceptions."),
                ("User and metadata", "Whoever you identified, plus any key/value pairs you set."),
                ("Device", "OS, architecture, build version, session id."));

            DocUI.H2(host, "Live signal");
            DocUI.Table(host,
                ("Heartbeats", "A periodic ping (60 s by default) — the basis for concurrent users, " +
                               "session counts and the crash-free rate. Turning them off darkens all three."),
                ("Frame statistics", "Sampled per heartbeat: FPS, slow-frame percentage, hitch count."),
                ("App hangs", "A background watchdog reports a main thread stalled past the " +
                              "threshold (5 s by default, 2 s minimum)."));

            DocUI.H2(host, "When the network is not there");
            DocUI.Para(host,
                "Undelivered payloads go to a write-ahead queue on disk and retry with exponential " +
                "backoff, then again on the next launch. Events and metrics are batched in a bounded " +
                "buffer and flushed on size, age, or app pause and quit — a player on a plane still " +
                "reports, later.");

            DocUI.Actions(host,
                ("Privacy and consent", "page:privacy-consent"),
                ("Configuration", "page:configuration"),
                ("Scripting basics", "page:scripting-basics"));
        }

        private static void BuildLinking(VisualElement host)
        {
            DocUI.H1(host, "Accounts, linking and tokens");

            DocUI.H2(host, "Two different tokens");
            DocUI.Para(host,
                "Confusing these is the most common setup mistake, so they are worth separating " +
                "before anything else.");
            DocUI.Table(host,
                ("Editor token", "Proves <b>you</b> are signed in. Lives per-user in EditorPrefs, " +
                                 "never in the project, never in version control. Created by " +
                                 DocUI.Link("Sign In", "action:open-signin") + "."),
                ("SDK token (" + TombstackPlugin.TokenPrefix + "…)", "Identifies <b>the game</b>. " +
                                 "Lives in the config asset, is meant to be committed, and ships " +
                                 "inside your build. Created by linking the project."));

            DocUI.H2(host, "Signing in");
            DocUI.Para(host,
                "<b>Window > Tombstack > Sign In</b>, with the account you created on the website. " +
                "Signing in is what lets the Hub list the studios and games this project can be " +
                "linked to.");
            DocUI.Actions(host,
                ("Open Sign In", "action:open-signin"),
                ("Create an account", "url:" + TombstackPlugin.WebsiteUrl));

            DocUI.H2(host, "Creating the game first");
            DocUI.Para(host,
                "Linking attaches this project to a <b>game</b>, and the Hub can only pick one that " +
                "already exists — there is no Create button in the editor. Signing up gives you a " +
                "studio, not a game, so on a fresh account the Hub's game dropdown reads " +
                "<b>— no games —</b> and <b>LINK THIS PROJECT</b> has nothing to link to.");
            DocUI.Para(host,
                "Games are created on the dashboard, under <b>Games > New game</b>: a name and an " +
                "engine. One title per game — the per-game SDK token is what scopes every report to " +
                "it, which is also why a second title needs a second game rather than a shared one.");
            DocUI.Actions(host, ("Create a game on the dashboard", "url:" + TombstackPlugin.GamesUrl));

            DocUI.H2(host, "Linking the project");
            DocUI.Para(host,
                "<b>Window > Tombstack > Hub</b>, <b>Connection</b> tab: choose the studio and the " +
                "game, then <b>LINK THIS PROJECT</b>. That issues the SDK token and writes the config " +
                "asset into a <b>Resources/</b> folder. A game created while the Hub was open shows " +
                "up behind <b>REFRESH</b>.");
            DocUI.Callout(host, "tip",
                "Being under <b>Resources/</b> is what makes the SDK zero-code: it finds its own " +
                "configuration on load and starts itself. Commit that asset — a teammate who pulls " +
                "the project is then already linked.");
            DocUI.Actions(host, ("Open the Hub", "action:open-hub"));

            DocUI.H2(host, "What else the Hub shows");
            DocUI.Bullets(host,
                "Live crash metrics and 30-day trends, without leaving the editor.",
                "A jump to the full web dashboard.",
                "The current link state, so it is obvious when a project is not linked.");

            DocUI.H2(host, "Unlinking and signing out");
            DocUI.Para(host,
                "Both live in <b>Edit > Project Settings > Tombstack</b>. Unlinking detaches the " +
                "project from the game; signing out clears the editor token on this machine only.");
            DocUI.Actions(host,
                ("Open Project Settings", "action:open-project-settings"),
                ("Next: Configuration", "page:configuration"));
        }

        private static void BuildConfiguration(VisualElement host)
        {
            DocUI.H1(host, "Configuration");
            DocUI.Para(host,
                "Two surfaces. The <b>config asset</b> travels with the project and carries the " +
                "capture toggles; <b>Project Settings</b> carries the endpoint and session-level " +
                "knobs. Everything defaults to on and sensible — you can ship without touching either.");

            DocUI.H2(host, "The config asset");
            DocUI.Para(host,
                "Created for you by linking, in a <b>Resources/</b> folder. Select it to get:");
            DocUI.Table(host,
                ("Auto Capture Exceptions", "Gates the automatic exception hooks. Off means only " +
                                            "what you report by hand is captured."),
                ("Upload Logs", "Session log capture and transmission."),
                ("Detect Unclean Shutdown", "The next-launch marker that catches hard crashes and OOM kills."),
                ("Auto Scene Breadcrumbs", "Drops a crumb on every scene change."),
                ("Send Heartbeats", "<b>Turning this off darkens live CCU, session counts and the " +
                                    "crash-free rate</b> — it is not a privacy toggle, it is the " +
                                    "signal those three are computed from."),
                ("Collect Frame Stats", "Per-heartbeat FPS, slow-frame percentage and hitch count."),
                ("Detect App Hangs", "The watchdog, plus its threshold (2 s minimum, 5 s by default)."),
                ("Capture Screenshot On Bug Report", "On by default — a player report without a " +
                                                     "picture is much harder to act on."),
                ("Capture Screenshot On Exception", "Off by default."));

            DocUI.H2(host, "Project Settings");
            DocUI.Para(host, "<b>Edit > Project Settings > Tombstack</b>:");
            DocUI.Table(host,
                ("Base URL", "Endpoint override, for a self-hosted tenant."),
                ("Heartbeat interval", "15 to 600 seconds. Shorter is finer-grained live data and " +
                                       "more requests."),
                ("Environment", "A label such as <b>production</b> or <b>staging</b>, so a QA build " +
                                "does not pollute your live numbers."),
                ("Require consent", "Nothing is captured or sent until your game grants it. See " +
                                    DocUI.Link("Privacy and consent", "page:privacy-consent") + "."),
                ("Sign out / Unlink", "Clears the editor token, or detaches the project."));
            DocUI.Actions(host, ("Open Project Settings", "action:open-project-settings"));

            DocUI.H2(host, "Changing your mind at runtime");
            DocUI.Para(host,
                "The capture toggles are not build-time only — the same switches can be flipped " +
                "while the game runs, which is how you honour a settings menu the player just changed.");
            DocUI.Code(host,
                "using AnkleBreaker.Tombstack;\n\n" +
                "Tombstack.SetCaptureEnabled(TombstackCapture.FrameStats, false);\n" +
                "Tombstack.SetCaptureEnabled(TombstackCapture.Heartbeats, true);");
            DocUI.Para(host,
                "Covers <b>Exceptions</b>, <b>Heartbeats</b>, <b>Breadcrumbs</b>, <b>FrameStats</b> " +
                "and <b>AppHangs</b>. Full list on the " +
                DocUI.Link("API reference", "page:api-reference") + ".");

            DocUI.Actions(host,
                ("Privacy and consent", "page:privacy-consent"),
                ("API reference", "page:api-reference"));
        }

        private static void BuildPrivacy(VisualElement host)
        {
            DocUI.H1(host, "Privacy and consent");
            DocUI.Callout(host, "warn",
                "This page describes what the SDK does. It is not legal advice — what your game " +
                "must ask, and where, depends on your jurisdiction and your audience.");

            DocUI.H2(host, "Consent gating");
            DocUI.Para(host,
                "Turn on <b>Require Consent</b> and nothing is captured, mirrored or reported until " +
                "your game says so:");
            DocUI.Code(host,
                "using AnkleBreaker.Tombstack;\n\n" +
                "// After the player answers your privacy prompt.\n" +
                "Tombstack.SetConsent(true);");
            DocUI.Para(host,
                "The gate is genuine rather than cosmetic: even a log pull triggered from the " +
                "server side is refused for a player without active consent.");

            DocUI.H2(host, "Who a report belongs to");
            DocUI.Para(host,
                "Before you identify anyone, the SDK still needs to tell one device from another — " +
                "otherwise \"200 crashes\" could be one player or two hundred. It derives a " +
                "<b>dev_</b> identifier locally, salted with your game token.");
            DocUI.Bullets(host,
                "The raw device identifier <b>never leaves the device</b> — only the derived value does.",
                "Because the salt is your game token, the same device is <b>unlinkable across " +
                "games</b>, including your own.",
                "Calling <b>SetUser</b> with a real id upgrades the session and merges what came " +
                "before it, so a crash from before sign-in is not orphaned.");
            DocUI.Code(host,
                "Tombstack.SetUser(\"user-123\");\n" +
                "Tombstack.SetUser(\"user-123\", steamId: \"7656119…\");");

            DocUI.H2(host, "What is sent");
            DocUI.Table(host,
                ("With a crash", "Message and stack, its signature, breadcrumbs, the session log, " +
                                 "optionally a screenshot."),
                ("With a heartbeat", "Session id, build version, OS, architecture, user id, and " +
                                     "frame statistics when enabled."),
                ("With an event", "Its name and whatever properties you passed."),
                ("Never", "Anything you did not send. Metadata and user ids are yours to choose — " +
                          "do not put personal data in an event property you would not put on a dashboard."));

            DocUI.Callout(host, "tip",
                "Shipping in the EU? The usual shape is: <b>Require Consent</b> on, your own prompt " +
                "at first launch, <b>SetConsent(true)</b> only if the player agrees, and a settings " +
                "toggle that calls <b>SetConsent(false)</b> later.");

            DocUI.Actions(host,
                ("Configuration", "page:configuration"),
                ("API reference", "page:api-reference"));
        }

        private static void BuildUpdating(VisualElement host)
        {
            DocUI.H1(host, "Updates and version pinning");

            DocUI.H2(host, "How this asset decides what is newest");
            DocUI.Para(host,
                "It reads the SDK repository's <b>tag</b> list and takes the highest semantic " +
                "version among them.");
            DocUI.Callout(host, "info",
                "The obvious source — GitHub's \"latest release\" — is wrong for this repository. " +
                "Releases stopped being cut long before the SDK stopped shipping, so that endpoint " +
                "still answers <b>v0.9.0</b> while the tags run far past it. A checker built on it " +
                "would offer to \"update\" everyone to a version a year behind the one the download " +
                "page hands out. Tags are what actually track the SDK, so tags are what this asset reads.");
            DocUI.Para(host,
                "Every tag is compared rather than trusting list order: GitHub returns them " +
                "newest-commit-first, which puts a patch cut on an older line ahead of the release " +
                "it does not supersede.");

            DocUI.H2(host, "Why the tag is pinned");
            DocUI.Para(host,
                "Unity records the resolved commit of a git dependency in <b>packages-lock.json</b> " +
                "and keeps honouring it. Re-adding the bare repository URL is therefore a no-op — " +
                "the user presses Update and nothing happens. Adding <b>#v0.19.1</b> changes the " +
                "dependency string itself, which forces a re-resolve and leaves the project on a " +
                "version a teammate can reproduce.");

            DocUI.H2(host, "How you are told");
            DocUI.Bullets(host,
                "Once per version, in the console — never a popup, never twice for the same version.",
                "On the status line of CLICKME, whenever it is shown.",
                "Answers are cached for six hours: the GitHub API allows 60 unauthenticated calls " +
                "an hour per IP, and a checker that spent them on every domain reload would start " +
                "failing exactly when you need it.",
                "<b>Check for updates</b> bypasses the cache when you want an answer now.");
            DocUI.Actions(host,
                ("Check for updates", "action:check-updates"),
                ("Open the Welcome window", "action:open-welcome"));

            DocUI.H2(host, "\"Ahead of the tags\"");
            DocUI.Para(host,
                "Not an error. The download page publishes tarballs that sometimes run slightly " +
                "ahead of the git tags, so an installed copy can legitimately be newer than " +
                "anything tagged. This asset says so rather than offering to move you backwards.");

            DocUI.H2(host, "Turning it off");
            DocUI.Para(host,
                "Two EditorPrefs, both per-machine: <b>AB.TombstackForUnity.AutoOpenWhenMissing</b> " +
                "(the SDK setup opening by itself while the SDK is missing) and " +
                "<b>AB.TombstackForUnity.NotifyUpdates</b> (the console notice). Set either to false.");

            DocUI.Actions(host,
                ("Changelog", "url:" + TombstackPlugin.ChangelogUrl),
                ("Troubleshooting", "page:troubleshooting"));
        }

        private static void BuildTroubleshooting(VisualElement host)
        {
            DocUI.H1(host, "Troubleshooting");

            DocUI.H2(host, "Installing");
            DocUI.H3(host, "The install button is disabled");
            DocUI.Para(host,
                "This editor is older than Unity " + TombstackPlugin.MinimumUnityVersion +
                ", which the SDK requires. Open the project in Unity 6. This asset stays importable " +
                "on older editors purely so it can tell you that.");

            DocUI.H3(host, "The install fails with a git error");
            DocUI.Para(host,
                "Unity resolves git packages with the git command line client. Install git, make " +
                "sure it is on the PATH, and <b>restart Unity</b> — Package Manager only reads the " +
                "PATH at editor startup. Or skip git entirely and use the tarball from the download " +
                "page via <b>Package Manager > + > Add package from tarball</b>.");
            DocUI.Actions(host, ("Open the download page", "url:" + TombstackPlugin.DownloadUrl));

            DocUI.H3(host, "\"The SDK is installed but this asset's editor assembly is not loaded\"");
            DocUI.Para(host,
                "Unity is still compiling, or a script elsewhere in the project has a compile error " +
                "that is stopping every assembly from rebuilding. Clear the console errors first; " +
                "this asset refuses to claim readiness it cannot verify.");

            DocUI.H2(host, "Signing in");
            DocUI.Table(host,
                ("\"Wrong email or password\"", "Reset your credentials on the web dashboard."),
                ("\"Too many attempts\"", "A rate limit, not a lockout. Wait a minute and try again."),
                ("\"Could not reach Tombstack\"", "Check <b>Project Settings > Tombstack > Base " +
                                                  "URL</b> — an override left pointing at a tenant " +
                                                  "that no longer exists produces exactly this."));

            DocUI.H2(host, "Linking");
            DocUI.H3(host, "The game dropdown says \"— no games —\"");
            DocUI.Para(host,
                "Nothing is broken: the account owns a studio but no game yet, and the Hub only " +
                "lists games — it cannot create one. Create it on the dashboard under <b>Games > New " +
                "game</b>, then come back and press <b>REFRESH</b>. See " +
                DocUI.Link("Accounts, linking and tokens", "page:linking") + ".");
            DocUI.Actions(host,
                ("Create a game on the dashboard", "url:" + TombstackPlugin.GamesUrl),
                ("Open the Hub", "action:open-hub"));

            DocUI.H3(host, "The game exists on the dashboard but is not in the list");
            DocUI.Para(host,
                "The Hub caches the studio and game lists from the sign-in call. Press " +
                "<b>REFRESH</b> in the Connection tab. If it is still missing, the game belongs to a " +
                "different studio than the one selected above it.");

            DocUI.H2(host, "Nothing on the dashboard");
            DocUI.Bullets(host,
                "<b>Is the project linked?</b> The Hub's Connection tab says so plainly. Unlinked " +
                "means there is no SDK token, and nothing to send it to.",
                "<b>Has a session been reported?</b> The dashboard needs at least one. Enter Play " +
                "Mode once.",
                "<b>Is consent required but never granted?</b> With Require Consent on and no " +
                "<b>SetConsent(true)</b>, silence is the correct behaviour.",
                "<b>Is the config asset under a Resources/ folder?</b> Outside one — or renamed — the " +
                "SDK cannot find it at load and never starts itself. The status line of " +
                DocUI.Link("CLICKME", "asset:Assets/AB/TombstackForUnity/CLICKME.asset") +
                " checks this for you: it loads the config the way a built game would and says so " +
                "when what comes back is not the asset you are editing.",
                "<b>Are exceptions being captured?</b> Check <b>Auto Capture Exceptions</b> on the " +
                "config asset — and <b>Send Exceptions In Editor</b> beside it, which mutes " +
                "automatic capture in the editor only, and makes a working integration look dead " +
                "from inside Unity.");
            DocUI.Para(host,
                "The " + DocUI.Link("demo scene", "page:demo-scene") + " answers most of these " +
                "without leaving the editor: its Inspector says whether the SDK actually " +
                "initialized, where it is sending, and whether consent allows it — which is the " +
                "difference between an empty dashboard and an SDK that never started.");
            DocUI.Actions(host,
                ("Open the demo scene", "action:open-demo-scene"),
                ("Open the Hub", "action:open-hub"),
                ("Open Project Settings", "action:open-project-settings"));

            DocUI.H2(host, "No live CCU or crash-free rate");
            DocUI.Para(host,
                "<b>Send Heartbeats</b> is off. Those three numbers are computed from the heartbeat " +
                "stream, so disabling it darkens them by design.");

            DocUI.H2(host, "Update checks keep failing");
            DocUI.Para(host,
                "\"GitHub rate limit reached\" means the unauthenticated hourly quota is spent — " +
                "shared office IPs manage this regularly. It clears on its own within the hour, and " +
                "nothing about the installed SDK is affected.");

            DocUI.H2(host, "Still stuck");
            DocUI.Actions(host,
                ("Report an issue", "url:" + TombstackPlugin.IssuesUrl),
                ("SDK repository", "url:" + TombstackPlugin.RepositoryUrl),
                ("Tombstack website", "url:" + TombstackPlugin.WebsiteUrl));
        }
    }
}
