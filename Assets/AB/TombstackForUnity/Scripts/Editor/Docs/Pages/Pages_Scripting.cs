using System.Collections.Generic;
using UnityEngine.UIElements;

namespace AnkleBreaker.TombstackForUnity.Editor.Docs
{
    /// <summary>"Scripting" tab — the calls a game actually makes, in the order a game needs them.
    /// Every snippet targets the SDK's public facade, <c>AnkleBreaker.Tombstack.Tombstack</c>.</summary>
    internal static class Pages_Scripting
    {
        public static void Register(List<DocPage> pages)
        {
            pages.Add(new DocPage
            {
                Id = "scripting-basics", Tab = DocRegistry.TAB_SCRIPTING, Order = 0,
                Title = "Basics: Init, consent, user",
                SearchText = "scripting basics init namespace using anklebreaker tombstack manual " +
                             "initialization setconsent setuser steamid setenvironment zero code facade",
                Build = BuildBasics,
            });
            pages.Add(new DocPage
            {
                Id = "diagnostics", Tab = DocRegistry.TAB_SCRIPTING, Order = 10,
                Title = "Breadcrumbs, exceptions and bug reports",
                SearchText = "breadcrumbs addbreadcrumb level category reportexception reportbug " +
                             "setusermetadata getdiagnostics player bug report screenshot try catch",
                Build = BuildDiagnostics,
            });
            pages.Add(new DocPage
            {
                Id = "events-metrics", Tab = DocRegistry.TAB_SCRIPTING, Order = 20,
                Title = "Events, metrics and the taxonomy",
                SearchText = "trackevent trackmetric setsamplerate sampling properties taxonomy " +
                             "trackprogression trackeconomy trackpurchase trackadimpression " +
                             "analytics funnel currency sink source",
                Build = BuildEvents,
            });
            pages.Add(new DocPage
            {
                Id = "multiplayer", Tab = DocRegistry.TAB_SCRIPTING, Order = 30,
                Title = "Multiplayer and server-side pulls",
                SearchText = "multiplayer match context setmatchcontext setserverinfo startmatch " +
                             "endmatch region hostname requestplayerlogs pulltarget " +
                             "onanomalousdisconnect server authoritative",
                Build = BuildMultiplayer,
            });
        }

        private static void BuildBasics(VisualElement host)
        {
            DocUI.H1(host, "Basics: Init, consent, user");

            DocUI.H2(host, "You probably do not need Init");
            DocUI.Para(host,
                "Linking the project writes a config asset into a <b>Resources/</b> folder, and the " +
                "SDK boots itself from it. That is the intended path: no bootstrap script, no call " +
                "order to get wrong, reporting alive before your first scene finishes loading.");
            DocUI.Callout(host, "tip",
                "Reach for manual initialization only when the token cannot live in the project — a " +
                "white-label build, a token fetched from your own backend, or a self-hosted tenant " +
                "chosen at runtime.");

            DocUI.H2(host, "Manual initialization");
            DocUI.Code(host,
                "using AnkleBreaker.Tombstack;\n\n" +
                "Tombstack.Init(\"tmb_your_token\", \"https://your-tenant.example.com\");\n\n" +
                "// Or with the optional arguments spelled out:\n" +
                "Tombstack.Init(\n" +
                "    gameToken: \"tmb_your_token\",\n" +
                "    endpoint: \"https://your-tenant.example.com\",\n" +
                "    heartbeatIntervalSeconds: 60f,\n" +
                "    environment: \"production\");");
            DocUI.Para(host,
                "Call it once, as early as you can — anything that crashes before it is not covered.");

            DocUI.H2(host, "Environment");
            DocUI.Para(host,
                "Label the build so a QA session does not land in your live numbers. Settable at " +
                "Init or later.");
            DocUI.Code(host,
                "Tombstack.SetEnvironment(\"staging\");");

            DocUI.H2(host, "Consent");
            DocUI.Para(host,
                "With <b>Require Consent</b> on, nothing is captured or sent until you say so. Wire " +
                "it to your own privacy prompt, and to the settings toggle that lets the player " +
                "change their mind.");
            DocUI.Code(host,
                "// After the player answers your prompt.\n" +
                "Tombstack.SetConsent(true);\n\n" +
                "// Later, if they opt out.\n" +
                "Tombstack.SetConsent(false);");
            DocUI.Para(host,
                "The details of what is and is not derived before consent are on " +
                DocUI.Link("Privacy and consent", "page:privacy-consent") + ".");

            DocUI.H2(host, "Identifying the player");
            DocUI.Para(host,
                "Until you call this, reports are attributed to a device-derived id. Calling it " +
                "upgrades the session and merges what came before, so a crash from before sign-in " +
                "still belongs to the right player.");
            DocUI.Code(host,
                "Tombstack.SetUser(\"user-123\");\n\n" +
                "// With a platform id, when you have one.\n" +
                "Tombstack.SetUser(\"user-123\", steamId: \"7656119…\");");

            DocUI.H2(host, "A bootstrap, if you want one");
            DocUI.Code(host,
                "using AnkleBreaker.Tombstack;\n" +
                "using UnityEngine;\n\n" +
                "public class TombstackBootstrap : MonoBehaviour\n" +
                "{\n" +
                "    private void Awake()\n" +
                "    {\n" +
                "        DontDestroyOnLoad(gameObject);\n\n" +
                "        // Only needed when the config asset is not doing this for you.\n" +
                "        Tombstack.Init(\"tmb_your_token\", \"https://your-tenant.example.com\");\n\n" +
                "        Tombstack.SetConsent(PlayerPrefs.GetInt(\"telemetry_ok\", 0) == 1);\n" +
                "        Tombstack.SetEnvironment(Debug.isDebugBuild ? \"staging\" : \"production\");\n" +
                "        Tombstack.AddBreadcrumb(\"Boot complete\");\n" +
                "    }\n" +
                "}");
            DocUI.Callout(host, "info",
                "The SDK ships this as its <b>Quick Start</b> sample — import it from Package " +
                "Manager once the SDK is installed, under Samples.");

            DocUI.Actions(host,
                ("Next: Breadcrumbs and bug reports", "page:diagnostics"),
                ("API reference", "page:api-reference"));
        }

        private static void BuildDiagnostics(VisualElement host)
        {
            DocUI.H1(host, "Breadcrumbs, exceptions and bug reports");

            DocUI.H2(host, "Breadcrumbs");
            DocUI.Para(host,
                "A rolling ring of the last things that happened, attached to every report. This is " +
                "what turns \"NullReferenceException in InventoryView\" into \"…right after the " +
                "player split a stack while the shop was open\".");
            DocUI.Code(host,
                "Tombstack.AddBreadcrumb(\"Entered the boss arena\");\n" +
                "Tombstack.AddBreadcrumb(\"Save failed, retrying\", BreadcrumbLevel.Warning);\n" +
                "Tombstack.AddBreadcrumb(\"Matchmaking started\", category: \"net\");");
            DocUI.Callout(host, "tip",
                "Crumb the <b>decisions and transitions</b>, not every frame: scene loads, mode " +
                "switches, purchases, network state changes, anything irreversible. Scene changes " +
                "can be crumbed for you — see " + DocUI.Link("Configuration", "page:configuration") + ".");

            DocUI.H2(host, "Exceptions you catch yourself");
            DocUI.Para(host,
                "Unhandled exceptions are captured automatically. Report the ones you swallow — a " +
                "caught exception that silently degrades the game is exactly the class of bug that " +
                "otherwise never reaches you.");
            DocUI.Code(host,
                "try\n" +
                "{\n" +
                "    LoadSaveGame(path);\n" +
                "}\n" +
                "catch (System.Exception e)\n" +
                "{\n" +
                "    Tombstack.ReportException(e);\n" +
                "    FallBackToNewGame();\n" +
                "}");

            DocUI.H2(host, "Letting players report bugs");
            DocUI.Para(host,
                "A bug report carries the same context a crash does — session log, breadcrumbs, " +
                "device — plus a screenshot by default. Give it a key, a pause-menu button, or a " +
                "form; the call is one line either way.");
            DocUI.Code(host,
                "Tombstack.ReportBug(\"The quest NPC will not talk to me\");\n" +
                "Tombstack.ReportBug(playerText, category: \"quests\");");
            DocUI.Callout(host, "tip",
                "Pass the player's own words through. A category you pick from a dropdown makes the " +
                "dashboard sortable; the free text is what makes the report reproducible.");

            DocUI.H2(host, "Metadata that travels with every report");
            DocUI.Code(host,
                "Tombstack.SetUserMetadata(new Dictionary<string, string>\n" +
                "{\n" +
                "    { \"build\", Application.version },\n" +
                "    { \"gpu\", SystemInfo.graphicsDeviceName },\n" +
                "    { \"save_slot\", currentSlot.ToString() },\n" +
                "});");
            DocUI.Callout(host, "warn",
                "Metadata lands on a dashboard your whole team can read. Do not put personal data " +
                "in it — see " + DocUI.Link("Privacy and consent", "page:privacy-consent") + ".");

            DocUI.H2(host, "Checking the SDK's own state");
            DocUI.Para(host,
                "Useful on a debug overlay when you want to know whether reporting is actually alive " +
                "on a player's machine.");
            DocUI.Code(host,
                "TombstackDiagnostics diag = Tombstack.GetDiagnostics();");

            DocUI.Actions(host,
                ("Next: Events and metrics", "page:events-metrics"),
                ("API reference", "page:api-reference"));
        }

        private static void BuildEvents(VisualElement host)
        {
            DocUI.H1(host, "Events, metrics and the taxonomy");
            DocUI.Para(host,
                "Everything here is batched and sent in the background — a bounded buffer flushed on " +
                "size, age, or app pause and quit. Calling these on a hot path is fine.");

            DocUI.H2(host, "Free-form events");
            DocUI.Code(host,
                "Tombstack.TrackEvent(\"level_complete\");\n\n" +
                "Tombstack.TrackEvent(\"level_complete\", new Dictionary<string, string>\n" +
                "{\n" +
                "    { \"level\", \"forest_03\" },\n" +
                "    { \"deaths\", deaths.ToString() },\n" +
                "});");

            DocUI.H2(host, "Metrics");
            DocUI.Para(host, "A number rather than an occurrence, with an optional unit.");
            DocUI.Code(host,
                "Tombstack.TrackMetric(\"load_time\", seconds, \"s\");\n" +
                "Tombstack.TrackMetric(\"party_size\", party.Count);");

            DocUI.H2(host, "Sampling the noisy ones");
            DocUI.Para(host,
                "Some events are worth having in aggregate but not one-for-one. Sample them by name " +
                "instead of adding your own counter.");
            DocUI.Code(host,
                "// Keep 5% of these.\n" +
                "Tombstack.SetSampleRate(\"projectile_fired\", 0.05f);");

            DocUI.Divider(host);
            DocUI.H2(host, "The standard taxonomy");
            DocUI.Para(host,
                "Four shapes the dashboard already understands. Using them gets you funnels, " +
                "economy balance and revenue views that a free-form event with the same data cannot " +
                "produce, because nothing downstream knows what the fields mean.");

            DocUI.H3(host, "Progression");
            DocUI.Code(host,
                "Tombstack.TrackProgression(ProgressionStatus.Start, \"forest\");\n" +
                "Tombstack.TrackProgression(ProgressionStatus.Fail, \"forest\", level: \"03\", attempt: 4);\n" +
                "Tombstack.TrackProgression(ProgressionStatus.Complete, \"forest\", level: \"03\");");
            DocUI.Para(host,
                "This is the one that answers \"where do players stop playing\" — the question a " +
                "crash dashboard alone never answers.");

            DocUI.H3(host, "Economy");
            DocUI.Code(host,
                "Tombstack.TrackEconomy(ResourceFlow.Source, \"gold\", 250, itemType: \"quest_reward\");\n" +
                "Tombstack.TrackEconomy(ResourceFlow.Sink, \"gold\", 120, itemType: \"weapon\", itemId: \"axe_02\");");
            DocUI.Callout(host, "info",
                "Sources and sinks logged consistently are what make currency inflation visible " +
                "before your economy is already broken.");

            DocUI.H3(host, "Purchases");
            DocUI.Para(host,
                "Amounts are in <b>minor units</b> — cents, not euros — so no float rounding ever " +
                "touches money.");
            DocUI.Code(host,
                "Tombstack.TrackPurchase(\"dlc_expansion\", \"steam\", \"EUR\", 1999);");

            DocUI.H3(host, "Ads");
            DocUI.Code(host,
                "Tombstack.TrackAdImpression(\"admob\", \"between_runs\");\n" +
                "Tombstack.TrackAdImpression(\"admob\", \"between_runs\", revenueMicros: 4200);");

            DocUI.Actions(host,
                ("Next: Multiplayer", "page:multiplayer"),
                ("API reference", "page:api-reference"));
        }

        private static void BuildMultiplayer(VisualElement host)
        {
            DocUI.H1(host, "Multiplayer and server-side pulls");
            DocUI.Para(host,
                "In a multiplayer game the interesting question is rarely \"which client crashed\" " +
                "but \"what was happening in that match\". These calls attach that context.");

            DocUI.H2(host, "Match context");
            DocUI.Code(host,
                "// Tag every subsequent report with the match it belongs to.\n" +
                "Tombstack.SetMatchContext(serverId: \"eu-west-7\", matchId: \"m_8f21\");\n\n" +
                "// Or let the SDK generate the id.\n" +
                "string matchId = Tombstack.StartMatch();\n" +
                "// ...\n" +
                "Tombstack.EndMatch();");

            DocUI.H2(host, "Server information");
            DocUI.Code(host,
                "Tombstack.SetServerInfo(region: \"eu-west\", hostname: \"gs-07.example.com\");");
            DocUI.Callout(host, "tip",
                "Region and hostname are what turn \"a few players report rubber-banding\" into " +
                "\"one host is bad\". Set them on the client too, not only on the game server.");

            DocUI.H2(host, "Asking a player's client for its logs");
            DocUI.Para(host,
                "Some failures only ever appear on one player's machine, and asking them to find a " +
                "log file rarely works. A pull requests the logs from the client the next time it " +
                "checks in.");
            DocUI.Code(host,
                "Tombstack.RequestPlayerLogs(\n" +
                "    Tombstack.PullTarget.User,\n" +
                "    \"user-123\",\n" +
                "    reason: \"Desync reported in match m_8f21\");");
            DocUI.Callout(host, "warn",
                "Consent-gated, without exception: a player who has not granted consent never " +
                "uploads logs, however the pull was triggered.");

            DocUI.H2(host, "Disconnects that should not have happened");
            DocUI.Para(host,
                "Report the ones your server considers anomalous, so they can be correlated with " +
                "what the client was doing at the time.");
            DocUI.Code(host,
                "Tombstack.OnAnomalousDisconnect(\"user-123\", reason: \"no heartbeat for 30s\");");

            DocUI.Actions(host,
                ("API reference", "page:api-reference"),
                ("Privacy and consent", "page:privacy-consent"));
        }
    }
}
