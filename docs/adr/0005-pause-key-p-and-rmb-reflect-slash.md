# ADR-0005: Tombol jeda `P` dan Tebasan Penggaris pantul tinta pada `RMB`

**Date**: 2026-12-23
**Status**: accepted
**Deciders**: Tim Lost in Folds (sumber: *Rencana MVP dan Backup*, 23 Des 2026)

## Context

GDD menggunakan `Tab` sebagai tombol jeda/menu (membuka Inventori, Skill Tree, Peta) dan `Shift` (tahan) sebagai *Block & Parry* khusus jalur Medieval. Pada target **Unity WebGL**, `Tab` sering bentrok dengan navigasi fokus browser, dan jalur Medieval/Tech serta fitur parry terpisah telah dipotong dari scope.

## Decision

1. Tombol jeda ditetapkan ke **`P`** (menghentikan simulasi dunia termasuk Penghapus).
2. Mekanik **Parry (`Shift`)** tidak dibuat. Sebagai gantinya, pada **Tier B**, **`RMB` (klik kanan)** menjalankan **Tebasan Penggaris** jarak dekat yang juga memantulkan proyektil tinta musuh.

## Alternatives Considered

### Alternative 1: Mempertahankan `Tab` untuk pause
- **Pros**: Konsisten dengan dokumen GDD.
- **Cons**: Di browser (WebGL), menekan `Tab` dapat memindahkan fokus keluar dari canvas game.
- **Why not**: Mengganggu UX pada target platform utama (WebGL).

### Alternative 2: Mempertahankan `Shift` block & parry terpisah
- **Pros**: Kedalaman mekanik bertahan lebih tinggi.
- **Cons**: Menambah satu state/input lagi di luar kebutuhan core loop dan tumpang tindih dengan dodge (`Space`).
- **Why not**: Menggabungkan pantulan tinta ke serangan `RMB` menjaga skema kontrol tetap ringkas.

## Consequences

### Positive
- Skema kontrol lebih ringkas dan aman di browser (`WASD`, `Mouse/LMB`, `RMB`, `Space`, `E`, `P`).
- Tetap mempertahankan kepuasan memantulkan proyektil musuh tanpa membangun sistem parry penuh.

### Negative
- Pemain yang terbiasa menekan `Esc`/`Tab` perlu melihat petunjuk tombol `P` yang jelas di UI.

### Risks
- Klik kanan di browser dapat memunculkan context menu WebGL. **Mitigasi:** pastikan template/handler WebGL mencegah context menu pada canvas.
