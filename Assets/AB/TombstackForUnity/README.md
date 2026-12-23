# Tombstack For Unity

Free Unity Asset Store package that **installs, documents and keeps up to date** the
[Tombstack SDK](https://github.com/AnkleBreaker-Studio/tombstack-unity) — crash, exception and
session telemetry for Unity games, by AnkleBreaker Studio.

The SDK is free and MIT licensed. The hosted service is free under 10 peak concurrent users.
This asset is the front door to both: one click to install, in-editor documentation, and a nudge
when a newer SDK version ships.

---

## Installation

1. Import the package from the Unity Asset Store (Window > Package Manager > My Assets).
2. On first load the **SDK setup** opens automatically. Press **Install**. Reopen it anytime via
   `Tools > AnkleBreaker > Dependencies Installer > Tombstack For Unity`, or from `CLICKME.asset`
   at the root of this folder.
3. Once the SDK is installed, `CLICKME.asset` becomes the hub, and the **Welcome window** that ships
   with the SDK (`Tools > AnkleBreaker > Tombstack > Welcome`) opens once to walk you through
   signing in and linking the project.

Requires **Unity 6000.0 or newer** to install the SDK — that floor is the SDK's, declared in its
`package.json`. This package itself compiles and opens on 2022.3 as well, on purpose: being able
to say *why* nothing will install beats failing to import at all.

---

## What is in the box

| Surface | Menu path | What it is |
|---|---|---|
| Welcome window | `Tools > AnkleBreaker > Tombstack > Welcome` | Ships with the SDK, not with this package, so GitHub users of the SDK see it too: sign in, link a game, watch reports arrive, more AnkleBreaker assets and studio news. |
| Documentation window | `Tools > AnkleBreaker > Tombstack For Unity > Documentation` | 20-page searchable manual, four tabs, clickable actions. |
| SDK setup | `Tools > AnkleBreaker > Dependencies Installer > Tombstack For Unity` | Standard AnkleBreaker entry point: install state and one Install button. Opens by itself while the SDK is missing. |
| `CLICKME.asset` | package root | Before the SDK, what to install. After, the AnkleBreaker hub the SDK ships: SDK and link status, the Welcome guide, four tiles (Install or update SDK, Tombstack Hub, Open the demo, Documentation). |
| Demo scene | `Examples/Scenes/TombstackDemo.unity` | One GameObject that throws an unhandled exception on Play, and whose Inspector fires every other kind of signal the SDK captures. CLICKME's **Open the demo** tile opens it. |

---

## Repository layout

```
Assets/AB/TombstackForUnity/
├── README.md
├── CLICKME.asset                         # entry-point ScriptableObject instance
├── Examples/                             # the only runtime code in the package
│   ├── Scenes/TombstackDemo.unity
│   └── Scripts/
│       ├── AnkleBreaker.TombstackForUnity.Examples.asmdef        # constrained on TOMBSTACK_SDK
│       ├── TombstackDemo.cs              # one public method per signal the SDK captures
│       └── Editor/
│           ├── AnkleBreaker.TombstackForUnity.Examples.Editor.asmdef
│           └── TombstackDemoEditor.cs    # the button panel + the three readiness checks
└── Scripts/Editor/
    ├── AnkleBreaker.TombstackForUnity.Editor.asmdef
    ├── Installer/                        # references nothing — always compiles
    │   ├── AnkleBreaker.TombstackForUnity.Installer.Editor.asmdef
    │   ├── TombstackPlugin.cs            # identity + presence probes + opening SDK windows
    │   ├── TombstackPrefs.cs             # every EditorPrefs key, in one place
    │   ├── TombstackWindows.cs           # delegate bridge to the editor assembly's windows
    │   ├── TombstackUpdateChecker.cs     # GitHub tags -> highest semver, 6 h cache
    │   ├── TombstackPluginInstaller.cs   # Client.Add pinned to a tag
    │   ├── TombstackDependenciesInstaller.cs  # startup gate + fallback window
    │   ├── TombstackSetupState.cs        # how far setup got, read through the SDK's public surface
    │   ├── TombstackDemoScene.cs         # finds + opens the demo scene, says why when it cannot
    │   ├── TombstackForUnityClickMe.cs   # CLICKME status line + Tombstack Hub menu
    │   └── Hub/                          # CLICKME inspector: draws the SDK's hub (generated)
    └── Docs/                             # DocPage / DocUI / DocActions / DocsWindow + Pages/
```

One runtime assembly, and only one: the demo component. It is `autoReferenced: false`, nothing else
in the package references it, and deleting `Examples/` removes it. Everything else is editor-only.

---

## Design notes

Six decisions that are not obvious from the code, and are load-bearing.

### 1. The installer assembly references nothing

`AnkleBreaker.TombstackForUnity.Installer.Editor` has an empty `references` array and never names
an SDK type. It has to keep compiling while the SDK is **absent** — that is the state it exists to
describe, and the state every user is in before their first install. Presence is probed through
loaded assemblies and `PackageInfo`, so a copy dropped straight into `Assets/` is detected too.

### 2. Update checks read tags, not releases

The obvious endpoint, `/releases/latest`, answers **v0.9.0** for the SDK repository — releases
stopped being cut long before the SDK stopped shipping, while tags run an order of magnitude
further. A checker built on it would offer to "update" every user to a version a year behind the
one the download page hands out. So `TombstackUpdateChecker` reads `/tags` and takes the **highest
semver among them** rather than the first entry: GitHub returns tags newest-commit-first, which
puts a patch cut on an older line ahead of the release it does not supersede.

A tarball from the download page can legitimately be newer than any tag, which is why
`TombstackUpdateStatus.Ahead` exists and reports rather than offering to move the user backwards.

### 3. Installs are pinned to a tag

Unity records the resolved commit of a git dependency in `packages-lock.json` and keeps honouring
it, so adding the bare repository URL a second time is a no-op — the user presses Update and
nothing happens. Adding `...git#v0.19.1` changes the dependency string itself, which forces a
re-resolve, and leaves the project on a version a teammate can reproduce.

### 4. The assembly names deliberately differ from the SDK's

The SDK owns `AnkleBreaker.Tombstack` and `AnkleBreaker.Tombstack.Editor`. Two assemblies with one
name is a compile error the moment both are in a project — and the whole job of this package is to
be present *before* the SDK is. Hence `AnkleBreaker.TombstackForUnity.*` throughout.

### 5. The setup checklist reads state, and admits when it cannot

`TombstackSetupState` answers "how far along is this project?" so the CLICKME status line says
where setup stands instead of four steps that look identical whether or not they were done. It reaches the SDK by reflection
over its **public** editor surface — `TombstackSession.IsSignedIn`,
`TombstackProjectSettingsSO.instance.IsLinked`, `TombstackConfigWriter.HasSdkToken()` — because
decision 1 forbids referencing it. Every answer is a tri-state, and a renamed member, an exception
or an editor mid-compile all land on `Unknown`, which renders exactly like the old unconditional
"not done yet". A checklist that lies is worse than one that cannot tick.

The step that earns its keep is linking. Linked in the Hub, the `tmb_` token reaching the project,
and a build being able to load that config are three different things, and only the first is
visible in the Hub. So the probe asks the last one the way the game does — an untyped
`Resources.Load("TombstackConfig")`, compared against the asset the editor is editing. A config
outside a `Resources/` folder, renamed, or shadowed by a duplicate fails there and nowhere else:
everything looks linked and nothing is ever sent.

That step also has a prerequisite the editor cannot satisfy. Linking binds the project to a **game**,
the Hub can only *pick* a game that already exists, and games are created on the dashboard — signing
up gives you a studio, not a game. A new buyer therefore reaches step 3, opens the Hub, and finds
`— no games —` in the dropdown with a LINK THIS PROJECT button that has nothing to link to. So the
unstarted state of step 3 names both branches — link an existing game, or create one — and carries a
button to `TombstackPlugin.GamesUrl` (`/games`, **not** `/games/new`: that path matches the
`/games/[gameId]` route with the id "new" and answers 200 with a game that does not exist). Once the
step is linked or attention-flagged the create button disappears: at that point the game exists and
offering to make another is noise.

### 6. The demo assembly is define-constrained, not reflected

Step 4 used to hand the buyer a line of code to paste into a script they had to find or write first.
It opens a scene now: one GameObject, `TombstackDemo`, that throws an unhandled exception a second
after Play starts — so the proof costs a keypress — and whose Inspector has a button per kind of
signal the SDK captures for everything else. That component *must* reference the SDK directly —
it is the sample code for `ReportBug`, `TrackEvent`, `AddBreadcrumb`, and reflection would make
it useless as an example — which puts it in direct conflict with decision 1.

The resolution is `versionDefines` + `defineConstraints` rather than a scripting define symbol:
`com.anklebreaker.tombstack` present  ->  `TOMBSTACK_SDK`  ->  both `Examples` assemblies compile. Absent,
Unity skips them entirely and the unresolvable reference costs nothing. That keeps the whole
mechanism inside our own two `.asmdef` files — a `DefineManager` writing into the buyer's Player
Settings would have churned a version-controlled project setting to solve a problem Unity already
solves declaratively. The name in `versionDefines` is copied from the SDK's `package.json`, where an
invented id would never fire and would fail silently.

The cost is one honest edge: with the SDK missing, the scene's component does not exist and the
scene would open on a missing script. `TombstackDemoScene` therefore gates on the assembly being
*loaded* rather than on the scene file existing, and says why in the console instead of opening
something broken.

The Inspector also refuses to imply more than it knows. Three conditions make every button silently
useless — no SDK, no project link, not in Play Mode — and a fourth, `SendExceptionsInEditor`, mutes
automatic capture in the editor **only**, which is exactly what a working integration looks like
when it is broken. All four are checked and named above the buttons. Same for the buttons whose
signal never becomes its own dashboard entry: `Debug.LogError` is a breadcrumb, a lone breadcrumb
ships with the *next* report, and a forced crash is reported on the *next launch* because there is
no native crash handler yet. A panel that fired all of these identically would manufacture false
negatives faster than the dashboard could clear them.

---

## Working on this package

Dedicated Unity project: `C:\Work\AnkleBreaker\ABPackage_TombstackForUnity` (Unity 6000.0.68f1).

- Branches: `Development-{Feature}` → `Development` → `main`. Never commit directly to the last two.
  `main` is this repository's stable branch, the same role `Release` plays elsewhere in the studio —
  there is no `Release` branch here, and naming one the README does not have is how a reader ends up
  pushing somewhere that does not exist.
- Commits: `[TAG] Scope, description` (`[FEAT]`, `[FIX]`, `[REFACTO]`, `[CLEAN]`, `[OPTI]`).
- Always open Unity before committing so `.meta` files are generated, then confirm they are staged.
- No `package.json`, `CHANGELOG.md` or `LICENSE.md` here: this is an Asset Store product, not a UPM
  package. Versions live in the git tag and the exported `.unitypackage` name.

### Adding a documentation page

1. Add a `DocPage` in the relevant `Docs/Pages/Pages_*.cs` `Register` method — give it an `Id`
   (kebab-case), a `Tab`, an `Order`, and `SearchText` (lower-case; the search box matches it).
2. Write the body with the `DocUI` helpers (`H1`, `Para`, `Bullets`, `Callout`, `Code`, `Table`,
   `Actions`, `TourStep`).
3. Link to it from elsewhere with `DocUI.Link("text", "page:your-id")`.

Link schemes available in both inline links and `Actions`: `page:`, `menu:`, `asset:`, `url:`,
`copy:`, `action:`. The `action:` targets are the operations this package owns — `install-sdk`,
`check-updates`, `open-welcome`, `open-package-manager`, `open-demo-scene`, `open-hub`,
`open-signin`, `open-project-settings`. Documentation that can perform the thing it describes never
has to tell the reader to go find a button somewhere else.

Prefer `action:` over `menu:` for anything the SDK owns. `ExecuteMenuItem` writes a console *error*
when the path is unknown, and the SDK's menus do not exist before it is installed — which is exactly
when a buyer is reading the manual.

---

## Links

- Tombstack — <https://tombstack.com>
- SDK repository — <https://github.com/AnkleBreaker-Studio/tombstack-unity>
- Native C/C++ SDK — <https://github.com/AnkleBreaker-Studio/tombstack-native>
- AnkleBreaker Studio — <https://www.anklebreaker-studio.com>
