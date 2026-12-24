# Lost in Folds — Handoff & Current State

Dokumen ini merangkum **status terkini codebase**, sistem yang sudah terimplementasi, hasil verifikasi terakhir, serta langkah berikutnya untuk tim dan AI agent yang melanjutkan pekerjaan.

> Rujukan utama: [AGENTS.md](../AGENTS.md) · [SSOT.md](SSOT.md) · [PLAN.md](PLAN.md) · [AGENT_WORKFLOW.md](AGENT_WORKFLOW.md) · [adr/README.md](adr/README.md)

---

## 1. Status Milestone & Perubahan Terbaru

### Fondasi Arsitektur & Horizontal Slice
- **Arsitektur Inti ([ADR-0007](adr/0007-eda-event-bus-over-dots-ecs.md)):** Pure C# EDA Event Bus (`Assets/Scripts/Core/Events/GameEventBus.cs`, `GameEvents.cs`) dan Repository Pattern (`IVillageSaveRepository`).
- **Scene Vertical Slice & Gym:** `Assets/Scenes/MvpVerticalSlice.unity` (dibangun via `Assets/Editor/MvpSceneBuilder.cs`) dan `Assets/Scenes/MovementCombatGym.unity` (dibangun via `Assets/Editor/GymSceneBuilder.cs`), melengkapi `PrototypeScene.unity`, `SampleScene.unity`, dan `kimmyTestScene.unity`.
- **Movement & Combat Gym (`Assets/Scripts/Core/GymSandboxController.cs`):** Sandbox runtime aman-WebGL (`Input System` + uGUI) dengan Zone A Slope Lab (`15°`/`30°`/`44°`/`55°`), Zone B Stairs & Step-Up Lab (`0.18m`/`0.28m`/`0.45m`), Zone C Dodge & Cover Course, serta summon musuh (`[1]`–`[5]`), Clear (`[C]`), Reset (`[R]`), God Mode (`[G]`), Eraser Chase (`[T]`), dan toggle aksesibilitas.
- **Karakter & kamera gym (23 Des 2026):** Kimi (`Assets/Prefabs/KimiVisual.prefab`) menggantikan kapsul placeholder. `KimiCombatView.cs` + `CombatPoseModel.cs` menampilkan tembak, Ruler Slash, squash & kilat saat kena hit, dan 4 tahap pudar HP di shader `PaperCharacter` (cara memegang senjata: lihat butir berikutnya). Kamera, jalan/lari (`Shift`), dan akselerasi disamakan dengan `PrototypeScene`; `Wall_South` tidak digambar (collider tetap ada) agar tidak menutupi kamera. Prefab ini salinan: Kimi di `PrototypeScene` belum memakai prefab tersebut.
- **Cara Kimi memegang senjata (24 Des 2026), di `PrototypeScene_KimiWayang` dan gym:** stapler di tangan kanan; saat menembak, tangan kiri ikut menopang dan badan memutar ke target, termasuk ketika lari menjauh dari target. Penggaris disimpan di punggung, dicabut tangan kiri saat menebas (tebasan cepat berikutnya berbalik arah), lalu disimpan lagi. Penggaris di punggung adalah pilihan sementara, tim boleh menggantinya.
  - Kode: `KimiCombatView` (urutan pose), `ProceduralArm` (lengan IK dua tulang), `PistolAimPose` & `RulerSwingPose` (posisi senjata), `RulerSwingModel` (waktu ayunan, pure C#). `KimiAnimatorView.FacesAim` membuat badan menghadap bidikan. Semua angka ada di Inspector `KimiCombatView`.
  - Pegangan adalah anak tulang: `PistolGrip` (tangan kanan), `RulerGrip` (tangan kiri), `RulerBack` (punggung); +Z = arah jari, +Y = arah jempol. Boleh digeser manual.
  - Stapler dan penggaris **masih balok placeholder**. Model asli: masukkan ke dalam `StaplePistol_Placeholder` (laras +Z) dan `Ruler_Placeholder` (bilah +Y), titik nol di gagang, dengan shader `PaperCharacter`. Menu *Lost in Folds → Fit Weapons To Kimi* membangun ulang balok dan pegangannya, jadi **menimpa edit manual**.
- **Root motion (23 Des 2026):** jalan/lari Kimi digerakkan perpindahan klip `UAL1_Standard_RM.fbx` (diimpor Humanoid); input tetap menentukan arah, dan `RootMotionSpeed.cs` menjaga rata-rata sesuai `GameTuningConfig`. Jika klip atau `timeScale` di `KimiLocomotion.controller` berubah, ukur ulang `_clipSpeedByBlend` di `KimiAnimatorView`. Dodge tetap jarak/durasi tuning. Musuh belum punya rig, jadi `StrideMotion.cs` menyatukan maju, lompat, dan gepeng dalam satu siklus; saat spawn mereka diturunkan ke lantai. Collider Skitter & Hound sengaja lebih tinggi dari badannya agar peluru setinggi dada tetap kena.
- **Cutscene pembuka di `PrototypeScene` (24 Des 2026):** `StrandedTrainIntroController` + Timeline `StrandedTrainIntro` (di `GameSystems`), sekitar 47 detik plus waktu menunggu tombol. Urutan: Kimi pingsan → kedipan mata dari sudut pandang Kimi → bangkit dan berbalik → sempoyongan ke panel → tombol darurat (E/Spasi; Kimi idle selama menunggu) → pintu macet → didobrak 3× (Kimi terpental, pintu bengkok, lalu pintu copot) → Kimi tersungkur di rumput → lihat sekitar, memeriksa pintu, lalu kontrol ke pemain. Tab melewati. Kilat putih dan guncangan kamera mengikuti `AccessibilitySettings`. Timeline, klip, dan kamera **dihasilkan** oleh `Assets/Editor/StrandedTrainTimelineBuilder.cs`; ubah angkanya di sana, karena edit manual hilang saat dibangun ulang. Saat dibangun, `FitPathToGround` memutar cutscene sekali di editor dan mengukur badan Kimi: tingginya disesuaikan supaya tidak menembus lantai atau rumput, dan jalurnya mengikuti kaki tumpuan supaya kaki tidak meluncur. Jadi kalau klip atau modelnya diganti, bangun ulang Timeline-nya. Rute jalan memakai `WalkRoute`; klip langkah mundur dan langkah di tempat (`StrandedIntro_WalkBackwards`, `_StepOnSpot`, `_DizzyOnSpot`) dihasilkan dari klip jalan. Tinggi panel tombol darurat pas dengan tangan Kimi (`StrandedTrainSceneBuilder`), jadi harus sama di semua scene. **Setelah dibangun ulang, cutscene di scene lain putus:** buka scene itu (sekarang hanya `PrototypeScene_KimiWayang`) dan jalankan menu *Lost in Folds → Copy Intro Cutscene To Open Scene*. Pembangunan ulang juga menggeser pembulatan angka di `Mat_SpaceCyanGlow`, `Mat_SpaceCyanTrim`, dan `Mat_TrainAmberLight`; perubahan itu boleh dibuang. Versi lama `CrashIntroController` tidak terpasang di scene; objeknya hanya ada di git stash "auto-stash before pull". Suara belum didengar dan WebGL belum diuji.
- **Teks di atas kepala Kimi (24 Des 2026):** `OverheadTextView` di `Player` mengetik kalimat satu per satu mengikuti kepala (tanpa balon). Muncul begitu cutscene pembuka selesai atau di-skip; kalimatnya di `GameSystems` → `StrandedTrainIntroController` → `Lines After Intro` (**masih placeholder, perlu diputuskan tim**). Dari skrip lain: `overheadText.Say("...", "...")`. Belum diuji di WebGL.
- **Kimi versi wayang (24 Des 2026):** `Assets/Scenes/PrototypeScene_KimiWayang.unity` adalah salinan `PrototypeScene` yang memakai mesh dari `Assets/Art/Characters/Kimi/Kimi_Wayang.fbx`: potongan tetap terpisah, ujung siku, lutut, dan pangkal tangan dibulatkan di titik putar tulangnya. Tulang, avatar, material, dan animasi tetap. `PrototypeScene` masih memakai model lama; kedua scene memakai aset Timeline yang sama, dan `StrandedTrainSceneBuilder` hanya membangun `PrototypeScene`. Bahu, pangkal paha, dan pergelangan kaki belum diubah. **Tim perlu memilih scene mana yang dilanjutkan.** Belum diuji di WebGL.
- **Tutorial (24 Des 2026), hanya di `PrototypeScene_KimiWayang`:** setelah cutscene, `TutorialController` (di `GameSystems`) menjalankan 8 langkah: cari penggaris → cabut (`E` 5×) → tebas 3 boneka → menghindar 2× → kalahkan Ink Blob → ambil Pistol Paku → tembak 3 segel di balik pagar → ganti halaman. Mati = ulang dari langkah itu; tahan `T` = lewati. **Kalimat, petunjuk, jumlah, dan urutan ada di `Assets/Data/TutorialConfig.asset`** (teks cerita placeholder, perlu diputuskan tim). Aturan hitungnya di `TutorialProgress.cs` (pure C#). Semua properti di `Page01_BangkaiKereta/Tutorial_Placeholder` adalah balok sementara dari menu *Lost in Folds → Add Tutorial To Open Book Scene*; menu itu **membangun ulang properti dan menimpa edit manual** (config tidak ditimpa). Properti disembunyikan, jangan di-`Destroy`, karena `BookPage` menyimpan referensinya. Collider di layer *Ignore Raycast* menahan karakter tetapi dilewati peluru (`Projectile`). Senjata di tangan harus memakai shader `PaperCharacter`, kalau tidak tertutup siluet putih. Di scene ini `Lines After Intro` dikosongkan; kalimat pembukanya ada di config. Belum diuji di WebGL.
- **Satu buku, terrain manual di `PrototypeScene` (23 Des 2026):** hanya ada satu model, `Buku1.fbx` (`Book/Buku1`); pengacak 3 bentuk buku dihapus atas keputusan tim. Terrain ditaruh manual sebagai child halaman (`Page01`, `Page02`, ...) yang punya `BookPage`, dan harus punya collider (centang *Generate Colliders* di import FBX). Semua child ikut melipat/pop-up. Titik muncul Kimi (`LeftEntry`/`RightEntry`) otomatis naik ke permukaan terrain lewat raycast saat mulai. Panjat/turun tebing (`PlayerTraversal`, state `Climb`/`Jump`/`Land`) masih ada tetapi **belum dipicu apa pun**. `CoverBuku`, `paper`, `paperHalama`, dan contoh `Buku` hanya dinonaktifkan.
- **Ganti halaman (23 Des 2026):** saat halaman berganti kamera mundur memperlihatkan seluruh buku, lalu maju lagi ke tempat Kimi muncul; saat jalan kamera normal. Angkanya `PageTurnFieldOfView`, `PageZoomSeconds` di `GameTuningConfig` bagian *Book Page Turn*, arah pandang di `wideViewOffset` (`BookPageTurnController`). Isi halaman baru muncul setelah kamera dekat Kimi. Lengkungan kertas di `PageCurl` (tepi bebas terangkat dulu dan mendarat terakhir, sudut dekat kamera duluan, sedikit berkibar). Shader komik sempat dicoba lalu **dihapus atas permintaan tim**. `Grass_Spine_1..4` menyambung rumput di tengah buku; halaman baru: duplikat halaman yang ada supaya ikut.
- **Kertas & isi halaman saat dibalik (23 Des 2026):** lembar terikat di lipatan `Buku1/Paper` dan mengikuti permukaannya (`BendingPageSheet.BindTo`), lalu jatuh tanpa melambat (`PageTurnEasing.LiftAndFall`). Isi halaman lama tidak disembunyikan: yang di halaman terangkat gepeng dan ikut lembar, yang di seberang tertekan lembar, lalu memudar. Bentuk lembar dikirim ke shader lewat `PageTurnShaderState.cs` → `PageTurn.hlsl` (rumput) dan `PaperPageFade.shader` (properti; material asli dipasang lagi setelahnya). Waktu pudar: `Lift Fade Window` dan `Across Fade Window` di objek `Book`. Properti yang melintang di atas lipatan hanya digepengkan dan memudar.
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

### PrototypeScene: Kimi, Buku Pop-up & Rumput Kertas (per 23 Des 2026)
`Assets/Scenes/PrototypeScene.unity` adalah scene kerja untuk karakter, perpindahan halaman, dan tampilan rumput.

1. **Pergerakan & animasi Kimi (`Assets/Scripts/Player/`):**
   - `PlayerController.cs` + `LocomotionFacing.cs`: jalan (`2,4`) dan lari dengan tahan `Left Shift` (`5`), hanya bila `_enableWalkRun` aktif; ada akselerasi. Badan menghadap kursor, lari tidak pernah diputar mundur.
   - `KimiAnimatorView.cs`, `SteppedAnimationClock.cs`, `TurnInPlaceStepper.cs`, `ProceduralBone.cs`, `ProceduralLeg.cs`: gerak patah-patah ala kertas, kepala mengikuti kursor, kaki melangkah saat berputar di tempat.
   - `PaperBackingView.cs` + `PaperCharacter.shader` / `PaperBacking.shader`: siluet kertas putih di belakang Kimi (stencil Ref 1).
2. **Perpindahan halaman (`Assets/Scripts/Dungeon/`):**
   - `PageTurnModel.cs` (pure C#), `PageTurnEasing.cs`, `BendingPageSheet.cs`, `BookPageTurnController.cs`: isi halaman terlipat, lembar berbalik, lalu halaman baru dan Kimi muncul *pop-up*. Durasi diatur di `GameTuningConfig`.
   - Tiap halaman adalah satu root di bawah `Book` (`Page01_BangkaiKereta`, `Page02_TempatBaru_Placeholder`) dan terdaftar di array `pages`. **Pivot root wajib tepat di permukaan kertas**, karena `localScale.y`-nya dianimasikan.
3. **Rumput kertas (`Assets/PaperGrass/`, assembly `PaperGrass`):**
   - Port Unity dari *Stylised 3D Pixel Grass* karya Dylearn (Godot), ditambah tampilan guntingan kertas: tepi halus, lipatan daun, bayangan antar helai.
   - `GrassWorld` (di scene): `GrassEnvironment` (tampilan kertas, awan) dan `GrassCharacterManager` (sibakan). `Paper Amount` di bawah `0.5` = tampilan Godot asli.
   - `PageXX / Grass` memuat `GrassPageFold` (rumput menyusut/tumbuh per bercak saat halaman dibalik) dengan anak `Grass_Left` dan `Grass_Right` (`GrassField`: luas, kepadatan, `Edge Fade` untuk transisi ke kertas; urutan X/Y/Z/W = belakang/depan/kiri/kanan).
   - `Player` memakai `GrassCharacter` (`Radius` = lebar sibakan). Warna di `Mat_Grass` dan `Mat_Ground` harus disamakan.
   - **Halaman baru:** duplikat objek `Grass` dari halaman lama ke root halaman baru, lalu ganti `Seed`.
   - **Lisensi:** aset rumput CC BY 4.0. Kredit **"Grass assets by Dylearn"** wajib tampil di game/halaman lomba. Detail dan catatan pemakaian AI ada di `Assets/PaperGrass/CREDITS.md`.
   - Project pembanding terpisah (di luar repo ini, hanya di komputer pembuat): `~/Projects/PaperGrass`.
4. **Optimasi render:**
   - Warna, bayangan, dan awan rumput dihitung per helai (*vertex*), bukan per piksel; helai di luar layar dilewati.
   - `PC_Renderer`: SSAO setengah resolusi. `PC_RPAsset`: *Opaque Texture* dimatikan. **Nyalakan lagi bila ada shader baru yang memakai `_CameraOpaqueTexture`/Scene Color.**
   - Render 1080p di editor (AMD Renoir iGPU, OpenGL): `14,6 ms` menjadi `±10,5 ms` per frame. WebGL memakai kualitas `Mobile`, yang memang tanpa SSAO dan Opaque Texture.

---

## 2. Status Verifikasi Terakhir

| Pemeriksaan | Status | Catatan |
|---|---|---|
| `dotnet build LostInFolds.Runtime.csproj --no-restore` | **Lulus (0 error, 0 warning)** | Diverifikasi setelah perbaikan terakhir `Projectile.cs` & `StaplePistol.cs`. |
| `dotnet build LostInFolds.Tests.EditMode.csproj --no-restore` | **Lulus (0 error, 0 warning)** | Kompilasi seluruh test suite EditMode bersih. |
| Unity Editor Kompilasi & Play Mode (`MovementCombatGym.unity`) | **Lulus (0 error)** | Diverifikasi via Unity MCP: `Ink=True Scrap=True Hound=True Bolt=True`, Play Mode `SummonMixedHorde()` (`ActiveEnemies=12`) & `StaplePistol.Fire()` (`Projectiles=1`) tanpa runtime error. |
| NUnit EditMode Test Runner (`Test Framework`) | **Lulus (118/118)** | Dijalankan via Unity MCP pada 24 Des 2026, setelah cara memegang senjata diperbaiki. |
| Play Mode `PrototypeScene.unity` | **Lulus (0 error dari game)** | Berjalan di rumput dan ganti halaman dua arah diperiksa lewat rekaman gambar. Setelah optimasi, Play Mode hanya dijalankan untuk pengukuran; ganti halaman belum diulang. |
| Shader rumput untuk WebGL (GLES3) | **Lulus kompilasi** | Hanya kompilasi varian shader, belum dijalankan di browser. |
| Build & Uji Browser Unity WebGL (Chrome/Edge) | **Belum dijalankan** | Wajib dijalankan sebelum gerbang milestone berikutnya. |

---

## 3. Langkah Berikutnya

- **Status Git (23 Des 2026):** sistem satu buku **belum di-commit** (`Assets/Art/Environment/3dModelBooks/`, `Scripts/Dungeon/`, `PlayerTraversal.cs`, `TraversalPath.cs`, `GameTuningConfig.cs`, `DefaultGameTuning.asset`, tes, `KimiLocomotion.controller`, `UAL2_Standard.fbx.meta`, `PrototypeScene.unity`, dan dokumen ini). Sertakan `.meta`-nya.
- **Langkah berikutnya untuk tim/agent:**
  1. Lakukan build **Unity WebGL** dan uji di Chrome & Edge (performa rumput di `PrototypeScene`, input `P`/`RMB`/`LMB`/`Space`, opsi aksesibilitas `DisableWhiteFlash` & `DisableScreenShake`). Bila berat, turunkan `Density` di `GrassField` lebih dulu.
  2. Ulangi uji ganti halaman dua arah dan pause (`P`) di `PrototypeScene` setelah optimasi.
  3. Verifikasi visual `StapleBolt`, VFX, audio prosedural, dan alur `MvpVerticalSlice.unity` di Play Mode.
  4. Ganti isi `Page02_TempatBaru_Placeholder` dengan aset sebenarnya.
  5. Periksa `Assets/_Recovery/` (cadangan otomatis Unity yang ikut ter-commit di `2816b7d`); hapus bila tidak diperlukan.
- **Keputusan yang menunggu tim:**
  - [SSOT.md](SSOT.md) menulis gerak "tanpa sprint" dan kecepatan "konstan", sedangkan `PlayerController` kini punya akselerasi dan opsi jalan/lari (`Left Shift`, `_enableWalkRun`). Sesuaikan salah satunya.
  - Hijau rumput berada di luar palet resmi. Pertahankan atau ubah warnanya.
  - Nilai `[NEEDS CONFIRMATION]` di [SSOT.md](SSOT.md) (HP/damage musuh, cap bonus `+2s`, biaya Kertas warga 1–3, nama 3 warga Tier B).
- **Masalah editor yang diketahui:** jendela Scene kadang gagal menyala saat masuk Play Mode dan terus memunculkan `NullReferenceException` di `SceneView.DoOnGUI` (bug internal Unity, bukan kode game). Solusi: tutup tab Scene, lalu buka lagi lewat **Window → General → Scene**.
