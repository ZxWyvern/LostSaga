# Lost in Folds — Workflow Agent

Dokumen ini mengatur **cara kerja harian AI coding agent** di repository `d:\LostSaga`.
Agar konteks tetap ringkas dan tidak duplikatif, setiap jenis informasi disimpan di satu tempat:

| Peran Dokumen | File | Isi |
|---|---|---|
| **Single Source of Truth (SSOT)** | [SSOT.md](SSOT.md) | Spesifikasi aktif, core loop, input, parameter `[TBH]`, palet, non-goals |
| **Domain Context / Glossary** | [CONTEXT.md](CONTEXT.md) | Definisi istilah domain, relasi konsep, ambiguitas terbuka |
| **Plan & Roadmap** | [PLAN.md](PLAN.md) | Jadwal 8 minggu, Tier A/B/C, gerbang keputusan, urutan pangkas, peran, checklist |
| **Architecture Decision Records** | [adr/README.md](adr/README.md) | Keputusan arsitektur/desain yang sulit dibalik beserta alasannya |
| **Agent Rules (auto-load)** | [../AGENTS.md](../AGENTS.md) | Aturan keras ringkas di root repo |

---

## 1. Kondisi Repository Saat Ini

- **Engine:** Unity **6000.3.8f1** (`URP 17.3.0`, `Input System 1.18.0`, `Test Framework 1.6.0`, `uGUI 2.0.0`, `AI Navigation 2.0.10`, `Timeline 1.8.10`)
- **MCP/Pipeline:** `com.anklebreaker.unity-mcp` (v2.41.5), `com.anklebreaker.tombstack` (v0.21.9), `com.unity.pipeline` (1.2.0 embedded/patched)
- **Scene aktif:** `Assets/Scenes/SampleScene.unity`, `Assets/Scenes/kimmyTestScene.unity`
- **Art:** `Assets/Art/Characters/Kimi/kimi.v2-rigged (1).fbx` (Git LFS) + folder kosong `Enemies/`, `Environment/`, `Items/`, `UI/`

### Rekomendasi Struktur Script

```text
Assets/Scripts/
├── Core/          # State mesin run, game loop, pause, scene flow, save data ringan
├── Player/        # Movement, free-aim, dodge, diegetic HP, input binding
├── Combat/        # Pistol Paku, Tebasan Penggaris pantul tinta (Tier B), projectile, hitstop
├── Enemies/       # Ink Blob (A), Scrap Skitter & Staple Hound (B)
├── Dungeon/       # Room flow (5 tetap di A; 6 acak + sobek di B), side treasure room, component pickup
├── Eraser/        # Timer 8 dtk/ruangan, bonus +2 dtk/kill, peringatan visual/audio
├── Village/       # Restore warga, pilihan upgrade, dialog singkat (B)
├── UI/            # Menu, panel cerita (A), indikator diegetic, opsi aksesibilitas (flash/shake)
└── Data/          # ScriptableObject config untuk angka balancing
```

---

## 2. Siklus Kerja Agent (SOP)

1. **Baca Konteks Relevan Dulu:**
   - Cek tier & batas scope di [PLAN.md](PLAN.md) dan daftar non-goals di [SSOT.md](SSOT.md).
   - Cek istilah domain di [CONTEXT.md](CONTEXT.md) jika berpotensi ambigu.
   - Cek [adr/README.md](adr/README.md) sebelum mengusulkan perubahan arsitektur atau kontrol.
   - Jika tugas menyentuh keputusan desain/cerita baru, berhenti dan konfirmasi ke tim (kepatuhan AI lomba).
2. **Rencanakan Minimal:**
   Untuk perubahan lintas 2+ file/sistem, buat rencana singkat (file yang disentuh, kontrak data, cara verifikasi) sebelum mengedit.
3. **Implementasi Terfokus:**
   - Satu fitur / bugfix per perubahan besar.
   - Pisahkan logika domain murni (C# tanpa `MonoBehaviour` bila wajar) dari komponen Unity.
   - Simpan angka balancing (`[TBH]`) di `ScriptableObject` pada `Assets/Scripts/Data/`.
   - Jangan ubah scene/aset milik anggota tim lain tanpa perlu (terutama `kimmyTestScene.unity` dan `.fbx` di `Assets/Art/Characters/Kimi/`).
   - Jangan ubah `Packages/manifest.json` atau `com.unity.pipeline` yang sudah di-patch tanpa alasan kuat.
4. **Verifikasi Unity:**
   - Jika Unity Editor aktif & MCP terhubung: cek error kompilasi (`unity_get_compilation_errors` / `script_recompile`), cek console (`unity_console_log` / `console_get`), dan uji Play Mode bila relevan.
   - Simpan scene/prefab yang dimodifikasi via MCP (`unity_scene_save` / `editor_save_all`).
   - Tambahkan EditMode test (`com.unity.test-framework`) untuk logika pure C# yang kritis (mis. kalkulasi timer Penghapus, bonus kill + cap).
5. **Catat Keputusan & Git Hygiene:**
   - Jika muncul keputusan arsitektur baru yang sulit dibalik, buat ADR baru dari [adr/template.md](adr/template.md) dan tambahkan ke [adr/README.md](adr/README.md).
   - Cek `git status` & `git diff`; pastikan setiap file aset baru menyertakan `.meta`.
   - Jangan commit `Library/`, `Temp/`, `Logs/`, `UserSettings/`.
   - Gunakan conventional commits (`feat:`, `fix:`, `docs:`, `refactor:`, `test:`, `chore:`).
