---
name: architecture
description: Enforce Lost in Folds clean Unity architecture — pure C# domain logic vs MonoBehaviour presentation, ScriptableObject tuning configs, WebGL-safe patterns, and strict Tier A/B/C scope boundaries. Use when designing systems, adding scripts under Assets/Scripts/, or implementing gameplay state.
---

# Lost in Folds — Architecture Rules

This skill defines the **project-local architecture** for **Lost in Folds** (Unity `6000.3.8f1`, `URP 17.3.0`, `Input System 1.18.0`, **Unity WebGL**). It overrides any global `architecture` skill from other projects.

> Always check `docs/SSOT.md`, `docs/CONTEXT.md`, `docs/PLAN.md`, and `docs/adr/README.md` before designing a system.

## Core Principles

1. **Pure C# Domain vs. MonoBehaviour Presentation:**
   - Keep rules, timers, state machines, and calculations in plain C# classes (no `MonoBehaviour`, minimal `UnityEngine` dependency) so they can be tested in EditMode via `com.unity.test-framework`.
   - Examples of pure C# modules: Eraser room timer & `+2s/kill` cap math, Run state transitions (`Village → Forward → Chase → Extracted/Failed`), HP internal value + diegetic stage selector, upgrade math.
   - `MonoBehaviour` components act as thin adapters: read input, forward commands to domain logic, and render/animate/play audio based on state changes.

2. **ScriptableObject Tuning (No Magic Numbers):**
   - Store all `[TBH]` balancing values in `ScriptableObject` assets under `Assets/Scripts/Data/`:
     - Movement speed (`±5 u/s`), melee slow (`-30%`), dodge duration (`0.25s`), i-frames (`0.2s`), distance (`3u`), cooldown (`0.6s`).
     - Hitstop (`0.05s`), HP (`100`), regen delay (`4s`), regen duration (`6s`).
     - Eraser rate (`8s/room`), kill stall (`+2s`), per-room stall cap.
     - Enemy HP/damage (`Ink Blob`, `Scrap Skitter`, `Staple Hound`).
   - Do not hardcode tuning numbers inside gameplay methods.

3. **Lightweight Wiring (No Heavy DI Frameworks):**
   - Keep dependencies explicit via constructor injection (for pure C# classes) and serialized Inspector references or small scene bootstrapper scripts (for `MonoBehaviour`s).
   - Do **not** introduce VContainer, Zenject, or other heavy DI/service frameworks unless the team explicitly approves an ADR.

4. **Folder Layout (`Assets/Scripts/`):**
   ```text
   Assets/Scripts/
   ├── Core/      # Run state machine, pause (P), scene flow, lightweight save
   ├── Player/    # WASD movement, free-aim, dodge, diegetic HP adapter
   ├── Combat/    # Staple Pistol (LMB), Ruler Slash reflect (RMB, Tier B), projectiles, hitstop
   ├── Enemies/   # Ink Blob (A), Scrap Skitter (B), Staple Hound (B)
   ├── Dungeon/   # Room flow (5 fixed A / 6 random + tear B), side treasure room, component pickup
   ├── Eraser/    # Eraser timer, kill-stall logic, visual/audio warning trigger
   ├── Village/   # Restored villagers (1 A / 3 B), permanent upgrade selection
   ├── UI/        # Menu, story panels (A), typewriter page number, accessibility toggles
   └── Data/      # ScriptableObject configs
   ```

5. **WebGL-Safe Constraints:**
   - Avoid threading (`System.Threading.Task.Run`), native desktop plugins, blocking file I/O, or `Application.Quit()` assumptions.
   - Use `PlayerPrefs` (or simple JSON wrapper) for lightweight persistent village progress (restored villagers) so it works cleanly in browser storage.

6. **Strict Scope Guardrails (Never Build):**
   Skill trees, separate `Shift` parry, weapon switching, mini-bosses, 2nd/3rd materials, 12-slot inventory, consumables, fast travel, dual endings, voice-over, Act II & III.
