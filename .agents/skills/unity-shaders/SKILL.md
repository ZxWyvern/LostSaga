---
name: unity-shaders
description: Guide shaders, materials, VFX, and post-processing for Lost in Folds 2.5D paper-craft style in Unity 6 URP 17.3 WebGL — enforces the official FPE-inspired palette, 4-stage diegetic HP fade, Eraser white-fade warning, and accessibility toggles. Use for any material, shader, lighting, or visual-feedback task.
---

# Lost in Folds — Paper-Craft Shaders & Visual Direction

This skill defines the **project-local visual/shader rules** for **Lost in Folds** (2.5D paper-craft, *Paper Mario* / *Fundamental Paper Education* look, Unity `6000.3.8f1`, `URP 17.3.0`, **WebGL**). It overrides any global `unity-shaders` skill from other projects.

> See `docs/SSOT.md` and `docs/adr/0006-diegetic-hp-and-no-minimap-hud.md`.

## 1. Official Color Palette
Always anchor materials, UI, and VFX to these colors:
- **Warm Cream** `#F4EBDD` — primary book paper background
- **Kraft Tan** `#C9A882` — cardboard, village structures, walls, wood
- **Charcoal Ink** `#2B2B2B` — sketch lines, ink enemies, typography
- **Editor Red** `#C0392B` — danger telegraphs, correction marks, critical hits (use sparingly)
- **Slate Blue** `#7A8DA6` — metal/tech accents and melancholic atmosphere

## 2. Readability & WebGL Compatibility First
- Prefer lightweight URP Shader Graph / HLSL shaders compatible with **WebGL2 / OpenGL ES 3.0**.
- Do **not** use PSX affine jitter, heavy screen-space raymarching, or compute shaders that fail or stall on WebGL laptops.
- Hazards, enemy projectiles, and the Eraser boundary must always remain high-contrast and immediately readable against `#F4EBDD` / `#C9A882`.

## 3. Required Visual Feedback Systems
- **4-Stage Diegetic HP (no HP bar/numbers):**
  1. `100–76%`: full color saturation, clean screen.
  2. `75–51%`: slight desaturation/fade, thin pencil scratch edge overlay.
  3. `50–26%`: pale sketch look, gray vignette, subtle heartbeat audio.
  4. `25–1%`: near paper-white/translucent, heavy pulsing dark vignette.
- **The Eraser Warning (Tier B):**
  - Approaching white-fade wall + edge tremble/warning in the last `±2s` before a room is erased.
- **Combat Juice:**
  - Paper tear / ink splash / staple spark particles on hit.
  - Paper-flip `180°` turn feel and optional subtle `12–15 fps` cut-out animation cadence.

## 4. Mandatory Accessibility Toggle
- Any **white flash** (Eraser fade/impact) and **screen shake** effect must read from a central accessibility setting so players can disable them from the menu (required release checklist item).
