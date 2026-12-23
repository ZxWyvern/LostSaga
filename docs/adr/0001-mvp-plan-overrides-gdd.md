# ADR-0001: Rencana MVP & Backup menggantikan GDD sebagai batas scope aktif

**Date**: 2026-12-23
**Status**: accepted
**Deciders**: Tim Lost in Folds (sumber: *Rencana MVP dan Backup*, Drays, 23 Des 2026)

## Context

*GDD Versi Konsolidasi* (32 halaman) mendefinisikan visi penuh 3 Act (112–120 halaman), dual skill tree, 4 senjata, 3 bahan crafting, inventori, consumable, boss 2 fase, dan 2 ending. Dengan asumsi kapasitas 4 orang × ±12 jam/minggu selama 8 minggu (±384 jam) menuju **GGJ Next 2027** (deadline 15 Maret 2027), membangun seluruh GDD memiliki risiko tinggi tidak selesai.

## Decision

*Rencana MVP dan Backup (23 Des 2026)* ditetapkan sebagai sumber kebenaran tertinggi untuk scope, platform, jadwal, dan kontrol aktif. Setiap tingkat rilis (A: Backup → B: MVP → C: Polish) wajib dapat dimainkan sampai tamat sebelum naik tingkat, dan fitur di luar daftar tersebut diklasifikasikan sebagai non-goal.

## Alternatives Considered

### Alternative 1: Mengikuti GDD Versi Konsolidasi apa adanya
- **Pros**: Selaras penuh dengan visi naratif dan mekanik awal.
- **Cons**: Hampir pasti melewati deadline 15 Maret 2027 dan meninggalkan banyak sistem setengah jadi.
- **Why not**: "Seru dan selesai" diprioritaskan di atas kesetiaan penuh pada GDD.

### Alternative 2: Memotong Act II–III tetapi mempertahankan sistem GDD lain (skill tree, inventori, 3 bahan)
- **Pros**: Terasa lebih dekat ke action roguelite penuh.
- **Cons**: Overhead UI, balancing, dan bug terlalu besar untuk 8 minggu.
- **Why not**: Menyulitkan pencapaian gerbang Backup 17 Januari.

## Consequences

### Positive
- Backup yang bisa dimainkan tamat tersedia 8 minggu sebelum deadline (17 Jan 2027).
- Agent dan anggota tim memiliki batas tegas fitur mana yang dilarang dibangun.

### Negative
- Sebagian identitas mekanik GDD (dualisme Tech vs Medieval, boss *The Editor*, dua ending) ditunda ke pasca-jam.

### Risks
- Scope creep saat pengembangan Tier B/C. **Mitigasi:** patuhi gerbang keputusan dan urutan pangkas di [../PLAN.md](../PLAN.md).
