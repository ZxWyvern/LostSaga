# ADR-0006: Darah diegetic 4 tahap tanpa bar HP dan HUD tanpa minimap

**Date**: 2026-12-23
**Status**: accepted
**Deciders**: Tim Lost in Folds (sumber: *GDD Versi Konsolidasi* hal. 4, 10–11, 24)

## Context

*Lost in Folds* mengutamakan estetika buku sketsa / paper-craft yang bersih. HUD penuh angka HP, bar stamina, dan minimap rumit mengurangi imersi serta memakan waktu pengerjaan UI. Selain itu, pemain perlu menghafal jalur saat fase maju untuk pelarian yang menegangkan saat Penghapus aktif.

## Decision

Kesehatan Kimi (internal ±100 HP) ditampilkan **100% secara diegetic** melalui 4 tahap pudarnya warna karakter dan efek vinyet layar (`100–76%`, `75–51%`, `50–26%`, `25–1%`). Posisi ruangan hanya menampilkan nomor halaman bergaya mesin tik (contoh: `Page 04`) tanpa minimap.

## Alternatives Considered

### Alternative 1: Bar HP numerik standar + minimap
- **Pros**: Informasi terbaca instan oleh semua pemain.
- **Cons**: Kurang selaras dengan identitas visual paper-craft dan menghilangkan elemen mengingat jalur saat fase maju.
- **Why not**: Mengurangi keunikan artistik dan tekanan navigasi saat fase pulang.

## Consequences

### Positive
- Layar bersih, menonjolkan visual Kimi dan dunia kertas.
- Menguatkan peran fase **maju** (pemain benar-benar memperhatikan dan mengingat jalur).

### Negative
- Risiko pemain baru tidak langsung sadar sisa HP kritis atau arah pulang saat playtest pertama.

### Risks
- Efek vinyet/kilatan putih terlalu agresif bagi pemain sensitif cahaya. **Mitigasi:** wajib sediakan opsi aksesibilitas untuk mematikan kilatan putih dan screen shake (checklist pra-pengumpulan), serta validasi keterbacaan pada playtest 17 Jan & 7 Feb.
