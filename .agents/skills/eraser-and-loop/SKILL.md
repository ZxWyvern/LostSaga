---
name: eraser-and-loop
description: Enforce Lost in Folds core MVP run loop, The Eraser chase timer (+2s per kill with room cap), pause key P, RMB Ruler Slash reflect (Tier B), and permanent villager restoration rules. Use when building or tuning Dungeon, Eraser, Combat, or Village gameplay.
---

# Lost in Folds — Core Loop & Eraser Mechanics

Follow this exact gameplay contract from `docs/SSOT.md`, `docs/adr/0003-single-resource-and-villager-upgrades.md`, `docs/adr/0004-eraser-chase-with-kill-stall.md`, and `docs/adr/0005-pause-key-p-and-rmb-reflect-slash.md`.

## 1. Two-Phase Run Loop
1. **Forward Phase (Maju):**
   - Doors do **not** lock.
   - The Eraser is **inactive**.
   - Player navigates and memorizes the path to the **Component** (and spots the optional **Side Treasure Room**).
2. **Component Pickup:**
   - Immediately activates **The Eraser** behind the player.
3. **Return Phase (Pulang):**
   - The Eraser devours **1 room every 8 seconds** (configurable in `ScriptableObject`).
   - Defeating an enemy stalls The Eraser by **+2 seconds**, clamped by a **per-room bonus cap** so players cannot stall indefinitely.
   - Side Treasure Room holds extra **Paper** at the cost of escape time.
4. **Resolution:**
   - **Extracted (Win):** Bank carried **Paper**, restore villagers (`1` in Tier A, `3` in Tier B), grant upgrade choice (**faster dodge**, **higher HP**, or **higher damage**).
   - **Failed (Lose):** Lose carried **Paper**, but **already-restored villagers remain permanently restored**.

## 2. Input Contract
| Input | Action | Tier |
|---|---|---|
| `WASD` | 8-directional move (no sprint/stamina) | A |
| Mouse + `LMB` | Free aim & shoot Staple Pistol | A |
| `RMB` | Ruler Slash (melee + reflects ink projectiles) | B |
| `Space` | Dodge with i-frames | A |
| `E` | Interact / tear shortcut | A / B |
| `P` | Pause (freezes simulation **including The Eraser**) | A |

- Never map pause to `Tab` (conflicts with WebGL browser focus).
- Never implement separate `Shift` parry.

## 3. Tier Guardrails
- **Tier A (Backup, 17 Jan):** 5 fixed rooms + 1 side treasure room, Staple Pistol, Ink Blob only, basic Eraser chase, 1 villager, 3 opening + 1 closing panels.
- **Tier B (MVP, 7 Feb):** 6 randomized templates + tear shortcut, RMB Ruler Slash reflect, Scrap Skitter + Staple Hound, Eraser audio/visual warnings, 3 villagers + short chats.
- **Tier C (Polish, 21 Feb):** Eraser Rampage final run, full village transformation, ending cutscene, animations/SFX/music.
- **Never cut:** Eraser, dodge, `+2s` kill time bonus, first villager.
