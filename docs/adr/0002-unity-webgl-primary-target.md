# ADR-0002: Unity WebGL sebagai platform target utama

**Date**: 2026-12-23
**Status**: accepted
**Deciders**: Tim Lost in Folds (sumber: *Rencana MVP dan Backup*, 23 Des 2026)

## Context

GDD awal menetapkan platform eksklusif PC (Windows & Mac). Namun dokumen *Rencana MVP dan Backup* mencatat bahwa panduan pihak ketiga menyebut peserta GGJ Next / G4C berusia sampai 18 tahun wajib mengirim tautan browser yang dapat dimainkan langsung, dan usia seluruh anggota tim belum dikonfirmasi.

## Decision

Target platform utama proyek adalah **Unity WebGL**, dengan syarat berjalan lancar di **Chrome dan Edge** pada laptop biasa. Build desktop tidak lagi menjadi prioritas utama atau prasyarat rilis.

## Alternatives Considered

### Alternative 1: Standalone PC (Windows/Mac) saja sesuai GDD
- **Pros**: Performa lebih longgar dan lebih mudah menarget shader/post-processing berat.
- **Cons**: Berisiko tidak memenuhi syarat pengumpulan berbasis browser bila ada anggota tim ≤18 tahun, serta lebih sulit diuji oleh playtester luar tim.
- **Why not**: Risiko diskualifikasi/hambatan submit terlalu tinggi.

## Consequences

### Positive
- Tautan browser memudahkan playtest eksternal (gerbang 17 Jan & 7 Feb) tanpa instalasi.
- Aman terhadap persyaratan link browser lomba.

### Negative
- Batasan memori, ukuran aset, shader URP, dan kompatibilitas API browser harus diperhatikan sejak Minggu 1.
- Dependensi native/desktop-only tidak dapat dipakai.

### Risks
- Performa turun atau shader bermasalah di WebGL. **Mitigasi:** uji build WebGL sejak gerbang pertama (3 Jan 2027) di Chrome dan Edge.
