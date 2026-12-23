# ADR-0003: Ekonomi satu bahan (Kertas) dan upgrade warga desa

**Date**: 2026-12-23
**Status**: accepted
**Deciders**: Tim Lost in Folds (sumber: *Rencana MVP dan Backup*, 23 Des 2026)

## Context

GDD mendefinisikan tiga bahan mentah (Logam, Kertas, Tinta), inventori 12 slot, peti desa (*Chest*), 2 consumable, sistem crafting *Alat Recall*, serta dual skill tree (Tech vs Medieval). Implementasi dan balancing seluruh sistem ekonomi ini memakan waktu besar tanpa jaminan membuat core loop lebih seru dalam 8 minggu.

## Decision

Proyek hanya menggunakan **satu bahan (Kertas)** untuk memulihkan **warga desa** (1 warga di Tier A, 3 warga di Tier B). Warga yang pulih bersifat permanen walau run berikutnya gagal dan langsung memberi pilihan upgrade (dodge lebih cepat, HP lebih tebal, atau damage naik). Inventori, bahan kedua/ketiga, consumable, dan skill tree tidak dibuat.

## Alternatives Considered

### Alternative 1: Tetap memakai 3 bahan + crafting + inventori 12 slot
- **Pros**: Lebih kaya secara eksplorasi dan sesuai visi GDD.
- **Cons**: Membutuhkan UI inventori/chest/fabricator dan balancing drop rate 3 resource.
- **Why not**: Waktu pengerjaan jauh melampaui batas jam MVP.

### Alternative 2: Upgrade acak tanpa keterlibatan warga desa
- **Pros**: Paling cepat diimplementasikan.
- **Cons**: Memutus hubungan mekanik dengan tema *Bounce Back* dan *Everyone Belongs Here*.
- **Why not**: Memulihkan warga sekaligus memberi upgrade menyatukan tema dan progresi dalam satu sistem.

## Consequences

### Positive
- UI ekonomi dan save data menjadi sangat sederhana.
- Progresi permanen (warga pulih tetap ada saat gagal) langsung mengkomunikasikan tema *Bounce Back*.

### Negative
- Variasi build jangka panjang berkurang dibanding dual skill tree.

### Risks
- Nilai Kertas terasa kurang bermakna jika terlalu mudah/sulit dikumpulkan. **Mitigasi:** tunning jumlah Kertas di ruang harta samping saat playtest gerbang 17 Jan.
