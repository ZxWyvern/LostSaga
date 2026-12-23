using System.Collections.Generic;
using AnkleBreaker.TombstackForUnity.Installer.Editor;
using UnityEngine.UIElements;

namespace AnkleBreaker.TombstackForUnity.Editor.Docs
{
    /// <summary>"Reference" tab — the lookup half of the manual: every public call, every editor
    /// surface, what this asset itself adds, and the limits worth knowing before shipping.</summary>
    internal static class Pages_Reference
    {
        public static void Register(List<DocPage> pages)
        {
            pages.Add(new DocPage
            {
                Id = "api-reference", Tab = DocRegistry.TAB_REFERENCE, Order = 0,
                Title = "API reference",
                SearchText = "api reference init setenvironment setconsent setuser trackevent " +
                             "trackmetric setsamplerate trackprogression trackeconomy trackpurchase " +
                             "trackadimpression addbreadcrumb reportexception reportbug " +
                             "setusermetadata getdiagnostics setcaptureenabled setmatchcontext " +
                             "setserverinfo startmatch endmatch requestplayerlogs onanomalousdisconnect",
                Build = BuildApi,
            });
            pages.Add(new DocPage
            {
                Id = "editor-reference", Tab = DocRegistry.TAB_REFERENCE, Order = 10,
                Title = "Editor windows and menus",
                SearchText = "editor windows menus window tombstack hub sign in project settings " +
                             "tools anklebreaker welcome documentation dependencies installer clickme " +
                             "menu paths assemblies namespace",
                Build = BuildEditor,
            });
            pages.Add(new DocPage
            {
                Id = "limits", Tab = DocRegistry.TAB_REFERENCE, Order = 20,
                Title = "Limits, platforms and pricing",
                SearchText = "limits platforms pricing free ccu concurrent users mit license unreal " +
                             "native c cpp roadmap buffer sizes retries backoff dedupe window " +
                             "session log size breadcrumb ring mcp cli",
                Build = BuildLimits,
            });
            pages.Add(new DocPage
            {
                Id = "faq", Tab = DocRegistry.TAB_REFERENCE, Order = 30,
                Title = "FAQ",
                SearchText = "faq questions does it cost anything build size does it slow my game " +
                             "team members offline il2cpp source available self host uninstall " +
                             "what if i already use another crash reporter",
                Build = BuildFaq,
            });
        }

        private static void BuildApi(VisualElement host)
        {
            DocUI.H1(host, "API reference");
            DocUI.Para(host,
                "One static facade, <b>AnkleBreaker.Tombstack.Tombstack</b>. Optional arguments are " +
                "shown with their defaults. Worked examples live under " +
                DocUI.Link("Scripting", "page:scripting-basics") + ".");
            DocUI.Code(host, "using AnkleBreaker.Tombstack;");

            DocUI.H2(host, "Initialization");
            DocUI.Table(host,
                ("Init(gameToken, endpoint, heartbeatIntervalSeconds = 60f, environment = null)",
                    "Starts the SDK by hand. Not needed when the config asset lives under Resources/."),
                ("SetEnvironment(environment)", "Labels the build — <b>production</b>, <b>staging</b>."),
                ("SetConsent(bool granted)", "Opens or closes the gate when Require Consent is on."),
                ("SetUser(userId, steamId = null)", "Identifies the player; merges the prior " +
                    "device-derived session into them."));

            DocUI.H2(host, "Analytics");
            DocUI.Table(host,
                ("TrackEvent(name, props = null)", "An occurrence. <b>props</b> is an optional " +
                    "string-to-string dictionary."),
                ("TrackMetric(name, double value, string unit = null)", "A measurement."),
                ("SetSampleRate(name, float rate0to1)", "Keeps a fraction of a noisy event, by name."));

            DocUI.H2(host, "Standard taxonomy");
            DocUI.Table(host,
                ("TrackProgression(ProgressionStatus, area, level = null, phase = null, attempt = 0)",
                    "Start / Fail / Complete — the funnel."),
                ("TrackEconomy(ResourceFlow, currency, double amount, itemType = null, itemId = null)",
                    "Source and sink, for currency balance."),
                ("TrackPurchase(productId, store, currencyCode, long amountMinorUnits)",
                    "Real money, in minor units — cents, not euros."),
                ("TrackAdImpression(network, placement, revenueMicros = double.NaN)",
                    "Ad impressions, with optional revenue."));

            DocUI.H2(host, "Diagnostics");
            DocUI.Table(host,
                ("AddBreadcrumb(message, BreadcrumbLevel level = Info, category = null)",
                    "Adds to the rolling ring attached to every report."),
                ("ReportException(exception)", "Reports an exception you caught yourself."),
                ("ReportBug(message, category = null)", "A player-facing bug report, with a " +
                    "screenshot by default."),
                ("SetUserMetadata(metadata)",
                    "A string-to-string dictionary carried by every subsequent report."),
                ("GetDiagnostics()", "Returns <b>TombstackDiagnostics</b> — the SDK's own state, for " +
                    "a debug overlay."));

            DocUI.H2(host, "Capture control");
            DocUI.Table(host,
                ("SetCaptureEnabled(TombstackCapture capture, bool enabled)",
                    "Flips a subsystem at runtime: <b>Exceptions</b>, <b>Heartbeats</b>, " +
                    "<b>Breadcrumbs</b>, <b>FrameStats</b>, <b>AppHangs</b>."));
            DocUI.Callout(host, "warn",
                "Disabling <b>Heartbeats</b> darkens live CCU, session counts and the crash-free " +
                "rate — they are computed from that stream.");

            DocUI.H2(host, "Multiplayer");
            DocUI.Table(host,
                ("SetMatchContext(serverId, matchId)", "Tags subsequent reports with a match."),
                ("SetServerInfo(region, hostname)", "Which host the session is on."),
                ("StartMatch()", "Generates and sets a match id; returns it."),
                ("EndMatch()", "Clears the match context."),
                ("RequestPlayerLogs(PullTarget target, targetValue, reason)",
                    "Asks a client for its logs. Consent-gated."),
                ("OnAnomalousDisconnect(userId, reason)", "Reports a disconnect worth correlating."));

            DocUI.Divider(host);
            DocUI.Callout(host, "info",
                "This page tracks the SDK's public surface as documented by its repository. The " +
                DocUI.Link("changelog", "url:" + TombstackPlugin.ChangelogUrl) +
                " is authoritative for anything added after the version you have installed.");
            DocUI.Actions(host,
                ("Changelog", "url:" + TombstackPlugin.ChangelogUrl),
                ("SDK repository", "url:" + TombstackPlugin.RepositoryUrl));
        }

        private static void BuildEditor(VisualElement host)
        {
            DocUI.H1(host, "Editor windows and menus");

            DocUI.H2(host, "Added by the SDK");
            DocUI.Para(host, "These exist only once the SDK is installed.");
            DocUI.Table(host,
                (TombstackPlugin.SignInMenuPath, "Sign in to your Tombstack account. The editor " +
                    "token is stored per-user, never in the project."),
                (TombstackPlugin.HubMenuPath, "Link the project, and see live crash metrics and " +
                    "30-day trends without leaving Unity."),
                ("Edit > Project Settings > Tombstack", "Endpoint override, heartbeat interval, " +
                    "environment, consent default, sign out and unlink."));
            DocUI.Actions(host,
                ("Open Sign In", "action:open-signin"),
                ("Open the Hub", "action:open-hub"),
                ("Open Project Settings", "action:open-project-settings"));

            DocUI.H2(host, "Added by this asset");
            DocUI.Para(host, "These work whether or not the SDK is installed — that is the point of them.");
            DocUI.Table(host,
                ("Tools > AnkleBreaker > Tombstack For Unity > Install or Update SDK",
                    "Installs the SDK, or updates it, pinned to its newest tag. Needs Unity 6 and Git."),
                ("Tools > AnkleBreaker > Tombstack For Unity > Documentation",
                    "This window."),
                ("Tools > AnkleBreaker > Dependencies Installer > Tombstack For Unity",
                    "The standard AnkleBreaker dependency entry point: the SDK setup, install state and " +
                    "one Install button. Opens by itself while the SDK is missing."),
                ("Tools > AnkleBreaker > Tombstack For Unity > Tombstack Hub",
                    "Opens the SDK's Hub. Disabled until the SDK is installed."),
                ("CLICKME.asset", "At the root of the package folder. Before the SDK, it says what to " +
                    "install. Once the SDK is installed, selecting it shows the hub the SDK ships: " +
                    "SDK and link status, the Welcome guide, and tiles for Install or update SDK, " +
                    "Tombstack Hub, Open the demo and Documentation."));
            DocUI.Para(host,
                "The Welcome window ships with the SDK, not with this asset, so people who install the " +
                "SDK from GitHub see it too: <b>Tools > AnkleBreaker > Tombstack > Welcome</b>, once the " +
                "SDK is installed.");
            DocUI.Actions(host,
                ("Open the Welcome window", "action:open-welcome"),
                ("Select CLICKME", "asset:Assets/AB/TombstackForUnity/CLICKME.asset"));

            DocUI.H2(host, "Assemblies");
            DocUI.Para(host,
                "Worth knowing if you reference things by assembly, or wonder why two similar names " +
                "coexist.");
            DocUI.Table(host,
                (TombstackPlugin.RuntimeAssemblyName, "The SDK's runtime assembly — the one that " +
                    "ends up in your player build."),
                (TombstackPlugin.EditorAssemblyName, "The SDK's editor assembly: Hub, Sign In, " +
                    "Project Settings."),
                ("AnkleBreaker.TombstackForUnity.Editor", "This asset's windows. Editor-only."),
                ("AnkleBreaker.TombstackForUnity.Installer.Editor", "This asset's installer. " +
                    "References nothing, so it keeps compiling — and can keep explaining itself — " +
                    "even when everything else is broken."),
                ("AnkleBreaker.TombstackForUnity.Examples", "The demo component, and the one " +
                    "assembly of this asset that compiles into a player build. Constrained on " +
                    "<b>TOMBSTACK_SDK</b>, so it compiles only once the SDK is installed, and " +
                    "deleting <b>Examples/</b> removes it."),
                ("AnkleBreaker.TombstackForUnity.Examples.Editor", "The demo's inspector. " +
                    "Editor-only, same define constraint."));
            DocUI.Callout(host, "info",
                "This asset deliberately does <b>not</b> reuse the SDK's assembly names. Two " +
                "assemblies with one name is a compile error the moment both are in a project, and " +
                "the whole job of this asset is to be present before the SDK is.");

            DocUI.Actions(host, ("Limits and pricing", "page:limits"));
        }

        private static void BuildLimits(VisualElement host)
        {
            DocUI.H1(host, "Limits, platforms and pricing");

            DocUI.H2(host, "Pricing");
            DocUI.Table(host,
                ("Free tier", "Under " + TombstackPlugin.FreeTierCcu + " peak concurrent users. No " +
                              "card required."),
                ("This asset", "Free, and always will be — it installs and documents the SDK."),
                ("The SDK", "Free and MIT licensed, source in the public repository."));
            DocUI.Actions(host, ("Pricing and plans", "url:" + TombstackPlugin.WebsiteUrl));

            DocUI.H2(host, "Platforms");
            DocUI.Table(host,
                ("Unity", "6 (6000.0) and newer. Mono and IL2CPP."),
                ("Native C / C++", "A standalone SDK, separate repository."),
                ("Unreal Engine", "On the roadmap."));
            DocUI.Actions(host, ("Native SDK", "url:" + TombstackPlugin.NativeSdkUrl));

            DocUI.H2(host, "Runtime shape");
            DocUI.Para(host,
                "The numbers below are the SDK's documented defaults. They matter when you are " +
                "deciding how chatty to be.");
            DocUI.Table(host,
                ("Exception dedupe", "Identical signatures collapse to one report per 60 seconds; " +
                                     "repeats become counter breadcrumbs."),
                ("Session log", "Rolling, around 512 KB, flushed off-thread."),
                ("Breadcrumbs", "A rolling ring of the most recent entries."),
                ("Event batching", "A bounded buffer, flushed on size, on age, or at app pause and quit."),
                ("Offline retries", "Exponential backoff with a capped number of attempts, then " +
                                    "again on the next launch."),
                ("Heartbeat interval", "60 s by default; configurable between 15 and 600 s."),
                ("App-hang threshold", "5 s by default, 2 s minimum."));

            DocUI.H2(host, "Not shipped yet");
            DocUI.Bullets(host,
                "<b>Native crash core</b> — Windows SEH, POSIX signals, Mach exceptions and on-disk " +
                "minidumps. Until it lands, unclean-shutdown detection is what covers crashes that " +
                "never reach managed code.",
                "<b>Breadcrumb categories</b> currently fold into the message as a <b>[category]</b> " +
                "prefix rather than being a field of their own.");
            DocUI.Callout(host, "info",
                DocUI.Link("Requirements and limitations", "page:requirements") +
                " spells out what each of those costs you in practice, and lists what this asset " +
                "itself does not do.");

            DocUI.H2(host, "Beyond the editor");
            DocUI.Bullets(host,
                "A <b>CLI</b> for scripted work against your project.",
                "An <b>MCP server</b>, so an AI assistant can triage crashes directly.");

            DocUI.Actions(host,
                ("Tombstack website", "url:" + TombstackPlugin.WebsiteUrl),
                ("FAQ", "page:faq"));
        }

        private static void BuildFaq(VisualElement host)
        {
            DocUI.H1(host, "FAQ");

            DocUI.H3(host, "Does this asset cost anything?");
            DocUI.Para(host,
                "No. It is free, and the SDK it installs is free and MIT licensed. The hosted " +
                "service is free under " + TombstackPlugin.FreeTierCcu + " peak concurrent users.");

            DocUI.H3(host, "Does this asset end up in my build?");
            DocUI.Para(host,
                "Only the demo. The installer, CLICKME and this manual are editor-only; " +
                "the demo component under <b>Examples/</b> is the one script of this asset that " +
                "compiles into a build, and deleting that folder removes it. The SDK it installs " +
                "does ship, because that is the part that has to run on a player's machine.");

            DocUI.H3(host, "Why not just add the git URL myself?");
            DocUI.Para(host,
                "You can, and " + DocUI.Link("Installation", "page:installation") + " tells you how. " +
                "What this asset adds is the tag resolution, the update notices, the reason the tag " +
                "is pinned in the first place, and a manual that does not require a browser.");

            DocUI.H3(host, "I removed the SDK. Did I break this asset?");
            DocUI.Para(host,
                "No. It never references the SDK's assemblies — it probes for them. With the SDK " +
                "gone it simply goes back to offering to install it.");

            DocUI.H3(host, "Will it slow my game down?");
            DocUI.Para(host,
                "The design intent is that it does not: the session log is flushed off-thread, " +
                "events are batched, screenshots are taken at end of frame and downscaled. Measure " +
                "on your own target hardware before shipping — that is true of any middleware.");

            DocUI.H3(host, "Does it work offline?");
            DocUI.Para(host,
                "Yes. Undelivered payloads go to a write-ahead queue on disk and retry later, " +
                "including across launches.");

            DocUI.H3(host, "IL2CPP and AOT platforms?");
            DocUI.Para(host,
                "Supported. The SDK avoids dynamic codegen and reflection-based serialization " +
                "beyond JsonUtility for exactly this reason.");

            DocUI.H3(host, "Can I self-host?");
            DocUI.Para(host,
                "Point <b>Base URL</b> in Project Settings at your own tenant, or pass the endpoint " +
                "to <b>Init</b>.");

            DocUI.H3(host, "My teammate pulled the project and is not linked.");
            DocUI.Para(host,
                "Check the config asset was committed. It carries the SDK token and lives under a " +
                "<b>Resources/</b> folder; the <i>editor</i> token is per-user and correctly absent " +
                "from the repository. See " + DocUI.Link("Accounts, linking and tokens", "page:linking") + ".");

            DocUI.H3(host, "I already use another crash reporter.");
            DocUI.Para(host,
                "They can coexist — both hook the same Unity callbacks without stopping each other. " +
                "Expect the same crash on two dashboards, and decide which one your team actually " +
                "reads.");

            DocUI.H3(host, "Something is wrong and this page did not cover it.");
            DocUI.Actions(host,
                ("Troubleshooting", "page:troubleshooting"),
                ("Report an issue", "url:" + TombstackPlugin.IssuesUrl),
                ("Tombstack website", "url:" + TombstackPlugin.WebsiteUrl));
        }
    }
}
