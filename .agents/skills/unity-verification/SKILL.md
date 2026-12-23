---
name: unity-verification
description: Verify Unity 6000.3.8f1 compilation, console errors, Play Mode behavior, EditMode tests, and git/.meta hygiene before claiming any Lost in Folds task is complete. Use after editing C# scripts, scenes, prefabs, materials, or assets.
---

# Lost in Folds — Unity Verification Loop

Do not mark a task complete until changes are verified against the real project state.

## 1. Compilation & Console Check (Unity Editor / MCP)
- When Unity Editor is open and MCP is connected:
  1. Trigger or check recompilation (`script_recompile` / `unity_get_compilation_errors`).
  2. Read Console (`console_get` / `unity_console_log`) and confirm **0 new errors**.
  3. If you modified a scene or prefab via MCP, save it explicitly (`unity_scene_save` / `editor_save_all`).
- When Unity Editor is not open, run an explicit check with what is available and note clearly that Editor Play Mode verification is still pending.

## 2. Logic & Play Mode Checks
- For pure C# domain logic (e.g., Eraser timer math, `+2s/kill` cap, run phase transitions, villager upgrade state), add or run EditMode tests via `com.unity.test-framework`.
- For scene/input/combat changes, test in Play Mode and verify:
  - Pause (`P`) freezes player, enemies, **and** The Eraser.
  - Dodge (`Space`) grants i-frames and cooldown properly.
  - No missing script/prefab references in the active scene.

## 3. WebGL & Git Hygiene
- Confirm no desktop-only APIs were introduced.
- Run `git status` and `git diff --stat`:
  - Every new/moved asset has its matching `.meta` file.
  - No unintended edits to `Packages/manifest.json`, `com.unity.pipeline`, `kimmyTestScene.unity`, or unrelated scenes.
  - No `Library/`, `Temp/`, `Logs/`, or `UserSettings/` files staged.
- Commit with conventional commits (`feat:`, `fix:`, `docs:`, `refactor:`, `test:`, `chore:`).
