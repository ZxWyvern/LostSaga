# Lost in Folds — Agent Rules

Repository ini adalah proyek Unity **6000.3.8f1** (`URP 17.3.0`, `Input System 1.18.0`) untuk **Lost in Folds** (target **GGJ Next 2027**, deadline **15 Maret 2027**).

> Peta konteks jangka panjang:
> - [docs/HANDOFF.md](docs/HANDOFF.md) — status terkini codebase, hasil verifikasi, dan langkah berikutnya
> - [docs/SSOT.md](docs/SSOT.md) — spesifikasi aktif, parameter tuning, input, palet, non-goals
> - [docs/CONTEXT.md](docs/CONTEXT.md) — glosarium istilah domain & ambiguitas
> - [docs/PLAN.md](docs/PLAN.md) — jadwal 8 minggu, tier A/B/C, gerbang keputusan, checklist rilis
> - [docs/adr/README.md](docs/adr/README.md) — Architecture Decision Records (alasan keputusan)
> - [docs/AGENT_WORKFLOW.md](docs/AGENT_WORKFLOW.md) — SOP kerja harian agent & struktur repo

## Aturan Keras

1. **Prioritas sumber kebenaran:**
   `Rencana MVP dan Backup (23 Des 2026)` mengalahkan `GDD Versi Konsolidasi` untuk urusan scope, platform, input pause, dan jadwal.
2. **Jangan bangun fitur di luar tier aktif.**
   Daftar fitur yang **tidak dibuat di tingkat mana pun**: skill tree, parry terpisah (`Shift`), ganti senjata, mini-boss, bahan kedua/ketiga, inventori, consumable, fast travel, dua ending, voice-over, Act II & III.
3. **Target platform utama: Unity WebGL.**
   Hindari dependensi yang hanya jalan di desktop/standalone. Setiap milestone wajib lolos uji WebGL di Chrome & Edge.
4. **Kepatuhan AI & lomba:**
   AI hanya membantu eksekusi teknis/dokumentasi — keputusan desain, cerita, dan gameplay tetap diputuskan tim. Catat pemakaian AI untuk deklarasi aset/proses.
5. **Integritas Unity & Git:**
   - Selalu sertakan file `.meta` saat memindahkan/menambah aset.
   - Jangan ubah `Packages/manifest.json` atau package `com.unity.pipeline` yang sudah di-patch tanpa alasan kuat.
   - Aset biner besar (`.fbx`, dll.) memakai Git LFS — jangan commit file korup atau duplikat.
   - Pastikan kompilasi C# bersih tanpa error di Console Unity sebelum menandai tugas selesai.
6. **Gaya kode & scope kecil:**
   Pisahkan logika domain (pure C#) dari `MonoBehaviour` presentasi bila memungkinkan, gunakan `ScriptableObject` untuk tuning angka balancing (durasi Penghapus, bonus kill, HP/damage), dan hindari hardcoded magic numbers.
7. **Format commit:**
   Gunakan conventional commits (`feat:`, `fix:`, `docs:`, `refactor:`, `chore:`, `test:`).
