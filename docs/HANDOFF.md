# Lost in Folds — Handoff & Current State

Dokumen ini merangkum **status terkini codebase**, sistem yang sudah terimplementasi, hasil verifikasi terakhir, serta langkah berikutnya untuk tim dan AI agent yang melanjutkan pekerjaan.

> Rujukan utama: [AGENTS.md](../AGENTS.md) · [SSOT.md](SSOT.md) · [PLAN.md](PLAN.md) · [AGENT_WORKFLOW.md](AGENT_WORKFLOW.md) · [adr/README.md](adr/README.md)

---

## 1. Status Milestone & Perubahan Terbaru

### Fondasi Arsitektur & Horizontal Slice
- **Arsitektur Inti ([ADR-0007](adr/0007-eda-event-bus-over-dots-ecs.md)):** Pure C# EDA Event Bus (`Assets/Scripts/Core/Events/GameEventBus.cs`, `GameEvents.cs`) dan Repository Pattern (`IVillageSaveRepository`).
- **Scene Vertical Slice & Gym:** `Assets/Scenes/MvpVerticalSlice.unity` (dibangun via `Assets/Editor/MvpSceneBuilder.cs`) dan `Assets/Scenes/MovementCombatGym.unity` (dibangun via `Assets/Editor/GymSceneBuilder.cs`), melengkapi `PrototypeScene.unity`, `SampleScene.unity`, dan `kimmyTestScene.unity`.
- **Movement & Combat Gym (`Assets/Scripts/Core/GymSandboxController.cs`):** Sandbox runtime aman-WebGL (`Input System` + uGUI) dengan Zone A Slope Lab (`15°`/`30°`/`44°`/`55°`), Zone B Stairs & Step-Up Lab (`0.18m`/`0.28m`/`0.45m`), Zone C Dodge & Cover Course, serta summon musuh (`[1]`–`[5]`), Clear (`[C]`), Reset (`[R]`), God Mode (`[G]`), Eraser Chase (`[T]`), dan toggle aksesibilitas.
- **Core Loop, Musuh & Desa:** `RunStateMachine`, `EraserTimer` (`8s/ruangan`, `+2s/kill` dengan cap), `StaplePistol`, `RulerSlash` (pantul tinta `RMB`), `InkBlobEnemy`, `ScrapSkitterEnemy`, `StapleHoundEnemy`, `VillageManager`, serta `AccessibilitySettings` (`DisableWhiteFlash`, `DisableScreenShake`).

### Feedback & Juice Overhaul (Audio, Shaders, VFX, Feel, Diegetic HUD)
1. **Audio & Tactile SFX (`Assets/Scripts/Audio/`):**
   - `AudioMixPolicy.cs`: kebijakan *mix* pure C# (per-cue cooldown anti-clipping, variasi mikro pitch/volume, eskalasi pitch kill/stall streak, timing detak jantung HP diegetic, intensitas gesekan Penghapus).
   - `ProceduralPaperSfxLibrary.cs`: synthesizer prosedural aman-WebGL (`AudioClip.Create` + `SetData`, tanpa `OnAudioFilterRead`/threading) untuk 21 cue + loop gesekan Penghapus sebagai fallback otomatis bila AudioClip di Inspector kosong.
   - `GameEventAudioBridge.cs`: terhubung ke seluruh 21 `GameEvents`, pool 6 `AudioSource` round-robin, dan layer loop sadar pause.
2. **Shaders, VFX & Cut-Out Visuals (`Assets/Shaders/`, `GameEventVfxBridge.cs`, `PaperFlipAndSquashVisual.cs`):**
   - `PaperCraftLit.shader`, `PaperFadeDiegetic.shader`, `EraserWhiteWave.shader`: tekstur pulp kertas & anyaman karton, arsir pensil bayangan, rim *Charcoal Ink* (`#2B2B2B`), 4 tahap pudar HP diegetic (`Full`, `Worn`, `Pale`, `Critical`), gelombang sobekan Penghapus (*Editor Red* `#C0392B`), dan cabang `_DisableFlash` untuk aksesibilitas.
   - `GameEventVfxBridge.cs`: VFX pooled berpalet FPE (serpihan kertas, cipratan tinta, isi stapler terpental, cincin pantulan) dengan fallback `GameManager.AccessibilitySettings`.
   - `PaperFlipAndSquashVisual.cs`: ritme animasi cut-out 14 fps, flip kertas 180°, *squash & stretch* berarah, dan penggerak `MaterialPropertyBlock` untuk `PaperFadeDiegetic`.
3. **Combat Feel, Kamera & Diegetic HUD:**
   - `HitstopController.cs`: skala *hitstop* berdasarkan bobot dampak + pemulihan `Time.timeScale` aman-WebGL saat pause/keluar run/kehilangan fokus.
   - `ScreenShakeController.cs`: *trauma* kuadratik Perlin + *Z-roll* + hentakan recoil berarah (nol saat `DisableScreenShake` aktif).
   - `FollowCameraController.cs`: *aim look-ahead* halus ke arah kursor (`Mouse.current`) dan *micro-zoom/FOV punch*.
   - `FloatingFeedbackBridge.cs`: popup uGUI gaya stempel tinta (`+2s STALL!`, `REFLECT!`, `+Paper`, `RUN BACK!`, `ERASER NEAR!`, transisi `Page XX`).
   - `DiegeticHudView.cs`: pulsa detak jantung tahap `Pale` & `Critical`, lonjakan vinyet merah saat terkena hit, peringatan kedekatan Penghapus, dan indikator `Page XX` gaya mesin tik.

### Perbaikan Proyektil & Staple Bolt
- **`Assets/Scripts/Combat/Projectile.cs`:** Mengganti `Physics.SphereCast` tunggal dengan `Physics.SphereCastNonAlloc` (`QueryTriggerInteraction.Ignore`) agar peluru tidak lagi membeku di tempat saat menyentuh collider pemilik (`_owner`) atau *trigger collider*. Menambahkan `RefreshTrailReference()` dan `TrailRenderer.Clear()` untuk kebersihan *object pool*.
- **`Assets/Prefabs/StapleBolt.prefab` & `Assets/Scripts/Combat/StaplePistol.cs`:** Mengubah mesh peluru dari `Sphere` pipih ke `Cube` ramping (`0.08, 0.05, 0.34`) dan menambahkan `TrailRenderer` ringan (gradasi *Warm Cream* ke *Slate Blue*, `0.075s`).

---

## 2. Status Verifikasi Terakhir

| Pemeriksaan | Status | Catatan |
|---|---|---|
| `dotnet build LostInFolds.Runtime.csproj --no-restore` | **Lulus (0 error, 0 warning)** | Diverifikasi setelah perbaikan terakhir `Projectile.cs` & `StaplePistol.cs`. |
| `dotnet build LostInFolds.Tests.EditMode.csproj --no-restore` | **Lulus (0 error, 0 warning)** | Kompilasi seluruh test suite EditMode bersih. |
| Unity Editor Kompilasi & Play Mode (`MovementCombatGym.unity`) | **Lulus (0 error)** | Diverifikasi via Unity MCP: `Ink=True Scrap=True Hound=True Bolt=True`, Play Mode `SummonMixedHorde()` (`ActiveEnemies=12`) & `StaplePistol.Fire()` (`Projectiles=1`) tanpa runtime error. |
| NUnit EditMode Test Runner (`Test Framework`) | **Belum dijalankan** | Perlu dijalankan langsung dari jendela Test Runner di Unity Editor. |
| Build & Uji Browser Unity WebGL (Chrome/Edge) | **Belum dijalankan** | Wajib dijalankan sebelum gerbang milestone berikutnya. |

---

## 3. Langkah Berikutnya

- **Status Git:** Seluruh perubahan kode, scene (`MvpVerticalSlice.unity`, `MovementCombatGym.unity`), aset animasi (`Assets/Art/Animation/`), dan dokumentasi sudah ter-commit & ter-push ke `origin/main`.
- **Langkah berikutnya untuk tim/agent:**
  1. Jalankan EditMode tests (`Assets/Tests/EditMode/`) dan Play Mode di Unity Editor untuk memverifikasi visual `StapleBolt`, VFX, audio prosedural, dan alur `MvpVerticalSlice.unity`.
  2. Lakukan build **Unity WebGL** dan uji di Chrome & Edge (cek performa, input `P`/`RMB`/`LMB`/`Space`, dan opsi aksesibilitas `DisableWhiteFlash` & `DisableScreenShake`).
  3. Tetapkan nilai final `[NEEDS CONFIRMATION]` di [SSOT.md](SSOT.md) (HP/damage musuh, cap bonus `+2s`, biaya Kertas warga 1–3, nama 3 warga Tier B).
