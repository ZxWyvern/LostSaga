# ADR-0004: Penghapus aktif saat pulang dengan bonus +2 detik per kill

**Date**: 2026-12-23
**Status**: accepted
**Deciders**: Tim Lost in Folds (sumber: *Rencana MVP dan Backup*, 23 Des 2026)

## Context

Pada GDD, *The Eraser* melahap ruangan sekitar 8 detik per ruangan secara berkala dengan peningkatan kecepatan +5% setiap kedalaman run baru. Namun tanpa insentif bertarung saat pelarian, keputusan paling aman bagi pemain selalu berlari lurus menghindari musuh, sehingga combat terasa kurang terhubung dengan kejar-kejaran.

## Decision

Fase run dibagi dua: saat **maju**, pintu tidak mengunci dan Penghapus belum aktif agar pemain mengingat jalur. Saat **komponen diambil**, Penghapus aktif dan melahap **1 ruangan tiap 8 detik**; setiap musuh yang dikalahkan pada fase **pulang** menahan Penghapus **+2 detik** (dengan batas tambahan maksimum per ruangan).

## Alternatives Considered

### Alternative 1: Penghapus berbasis timer murni tanpa bonus kill (GDD)
- **Pros**: Lebih sederhana dan tekanan waktu konstan.
- **Cons**: Mengurangi nilai taktis pertarungan saat pulang — musuh hanya menjadi penghalang untuk dihindari.
- **Why not**: Bonus waktu per kill menciptakan dilema risiko-hadiah ("bertarung beli waktu vs kabur").

### Alternative 2: Mengunci pintu ruangan sampai musuh habis
- **Pros**: Memaksa pemain melawan semua musuh.
- **Cons**: Memperlambat fase pulang dan merusak tempo pelarian panik dari Penghapus.
- **Why not**: Bertentangan dengan inti ketegangan *push-your-luck* saat dikejar.

## Consequences

### Positive
- Menghubungkan langsung sistem combat, navigasi ingatan, dan tekanan waktu.
- Ruang harta samping menjadi godaan risiko yang jelas.

### Negative
- Membutuhkan kalibrasi cermat antara kecepatan lari, kepadatan musuh, dan batas cap bonus waktu per ruangan.

### Risks
- Pemain bisa men-stall Penghapus terlalu lama (eksploitasi kill) atau merasa tidak mungkin selamat. **Mitigasi:** wajibkan batas waktu tambahan per ruangan dan uji sejak gerbang 3 Jan.
