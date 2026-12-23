---
name: pipeline
description: Owns URP 17.3 rendering pipeline, Unity WebGL build target, scene flow, asset/LFS/.meta hygiene, and patched com.unity.pipeline rules for Lost in Folds. Use when configuring URP assets, building for WebGL, modifying scenes, or managing packages and assets.
---

# Lost in Folds — Rendering, WebGL & Build Pipeline

This skill defines the **project-local pipeline** for **Lost in Folds** (Unity `6000.3.8f1`, **URP `17.3.0`**, **WebGL primary target**). It overrides any global `pipeline` skill from other projects.

> See `docs/adr/0002-unity-webgl-primary-target.md` and `docs/PLAN.md`.

## 1. Platform Target: Unity WebGL
- Primary deliverable is a **Unity WebGL** build that runs smoothly in **Chrome and Edge** on ordinary laptops.
- Test WebGL builds at every milestone gate (`3 Jan`, `17 Jan`, `7 Feb`, `21 Feb`).
- Prevent right-click browser context menu on the WebGL canvas so `RMB` (Tier B Ruler Slash) works cleanly without opening a browser menu.
- Never assume desktop-only APIs, fullscreen exclusives, or high VRAM budgets.

## 2. URP 17.3 Asset Hygiene
- Project uses `Assets/Settings/PC_RPAsset.asset` and `Assets/Settings/Mobile_RPAsset.asset` (upgraded to `k_AssetVersion: 13`).
- Avoid heavy multi-pass Renderer Features, expensive real-time GI, or large shader variant explosions that bloat WebGL load times and break browser shaders.
- Keep lighting simple and readable for the 2.5D paper-craft look.

## 3. Scenes & Flow
- Active scenes currently in repo:
  - `Assets/Scenes/SampleScene.unity`
  - `Assets/Scenes/PrototypeScene.unity`
  - `Assets/Scenes/kimmyTestScene.unity` (character test — do not overwrite without checking)
- Use standard `SceneManager` scene loading (do **not** introduce Addressables for this 8-week scope).
- Keep all playable scenes registered cleanly in Build Settings / Build Profiles before WebGL verification.

## 4. Packages & Unity Pipeline Integrity
- Do **not** remove or alter the embedded/patched `com.unity.pipeline` (`1.2.0`) package without explicit reason and verification.
- Keep `Packages/manifest.json` changes minimal and intentional.

## 5. Git, `.meta`, and LFS Rules
- Always include `.meta` files when adding, moving, or renaming any asset under `Assets/`.
- Binary art assets (`.fbx`, `.png`, etc.) are tracked with **Git LFS** — check `git status` and avoid committing duplicate or corrupted exports.
- Never commit `Library/`, `Temp/`, `Logs/`, `UserSettings/`.

## 6. Pre-Submission Release Checks
- WebGL runs cleanly in Chrome & Edge on a normal laptop.
- Game is completable from menu to ending screen without assistance.
- Accessibility toggles present: disable **white flashes** and **screen shake**.
- AI usage declaration and asset credits documented.
