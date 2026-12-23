# Lost in Folds — Rencana Eksekusi (PLAN)

Jadwal, tier rilis, gerbang keputusan, pembagian peran, dan checklist pra-pengumpulan berdasarkan *Rencana MVP dan Backup (23 Des 2026)*.

> Untuk spesifikasi aktif lihat [SSOT.md](SSOT.md). Untuk alasan pemilihan scope lihat [ADR-0001](adr/0001-mvp-plan-overrides-gdd.md).

---

## 1. Asumsi Kapasitas & Linimasa

- **Mulai:** 28 Desember 2026
- **Deadline pengumpulan GGJ Next 2027:** 15 Maret 2027 (portal G4C sebelum 29 Maret bila ikut lomba)
- **Tim:** 4 orang × ±12 jam/minggu (±384 jam dalam 8 minggu) — *asumsi*

```text
28 Des 2026 ──► 3 Jan (Prototipe inti)
            ──► 17 Jan (A: Backup)
            ──► 7 Feb  (B: MVP)
            ──► 21 Feb (C: Polish / Feature Freeze)
            ──► 14 Mar (Cadangan bugfix saja)
            ──► 15 Mar (Kumpulkan)
```

---

## 2. Tiga Tingkat Rilis

Prinsip: **Setiap tingkat harus bisa dimainkan sampai tamat sebelum naik ke tingkat berikutnya.**

| Aspek | A: Backup (`17 Jan`) | B: MVP (`7 Feb`) | C: Polish (`21 Feb`) |
|---|---|---|---|
| **Durasi main** | 3–5 menit | 10–15 menit | 15–20 menit |
| **Ruangan** | 5 urutan tetap, 1 ruang harta samping | 6 template diacak, jalan pintas sobek | Sama |
| **Serangan** | Pistol Paku | + Tebasan Penggaris yang memantulkan tinta | Sama |
| **Musuh** | Ink Blob | + Scrap Skitter, Staple Hound | Sama |
| **Penghapus** | Kejar saat pulang, kill menahan | + peringatan visual & audio | + run final "Amukan Penghapus" |
| **Desa** | 1 warga pulih, beri 1 upgrade | 3 warga, pilih 1 upgrade tiap pulang | Desa berubah penuh |
| **Bahan** | Kertas | Kertas | Kertas |
| **Cerita** | 3 panel pembuka, 1 penutup | + obrolan singkat tiap warga | + 1 cutscene ending |
| **Aset** | Placeholder boleh | Art final untuk semua yang tampil | Animasi, SFX, musik |

---

## 3. Gerbang Keputusan (Decision Gates)

> **Aturan keras:** Kalau sebuah gerbang tidak lolos, **berhenti menambah fitur**.

| Tanggal | Syarat Lolos | Tindakan Jika Gagal |
|---|---|---|
| **3 Jan** | Gerak, dodge, 1 musuh, dan Penghapus jalan di WebGL; kejar-kejarannya terasa seru | Ubah aturan Penghapus sebelum membuat aset |
| **17 Jan (A)** | Build A tamat tanpa crash, dicoba 3 orang luar tim | Semua orang fokus ke A sampai lolos |
| **7 Feb (B)** | Build B tamat, pemain baru paham tanpa dijelaskan | Kumpulkan A, ambil bagian B yang sudah stabil |
| **21 Feb (C)** | Fitur beku; fitur C yang belum stabil dibuang | Kumpulkan B |

---

## 4. Urutan Pangkas (Jika Waktu Mepet)

Pangkas berurutan dari atas:
1. Amukan Penghapus
2. Cutscene ending
3. Acak ruangan
4. Jalan pintas sobek
5. Staple Hound
6. Warga ketiga

**Tidak boleh dipangkas:**
- Penghapus
- Dodge
- Bonus waktu dari kill (+2 detik)
- Warga pertama

---

## 5. Pembagian Peran Tim

| Peran | Tingkat A (Backup) | Tingkat B & C (MVP & Polish) |
|---|---|---|
| **Programmer Gameplay** | Gerak, dodge, pistol, Ink Blob | Tebasan pantul, musuh baru, Amukan Penghapus |
| **Programmer Sistem** | Penghapus, alur ruangan, menu, build WebGL | Acak ruangan, upgrade warga, jalan pintas, simpan data |
| **Artist** | Kimi, Ink Blob, 1 set ruangan | Desa, NPC, musuh, VFX |
| **Desainer & Audio** | Layout, angka balancing, playtest | Obrolan warga, SFX, musik |

---

## 6. Minggu 1 Prioritas Teknis (Target Gerbang 3 Jan)

- [ ] Tetapkan angka awal HP & damage **Ink Blob** (serta draft awal Scrap Skitter & Staple Hound) di `ScriptableObject`.
- [ ] Setup struktur `Assets/Scripts/` (`Core`, `Player`, `Combat`, `Enemies`, `Dungeon`, `Eraser`, `Data`).
- [ ] Implementasi gerak `WASD`, free-aim mouse, tembak Pistol Paku (`LMB`), dan dodge (`Space` + i-frames).
- [ ] Implementasi 1 musuh **Ink Blob** (lompat + tembak bola tinta).
- [ ] Implementasi **Penghapus** dasar (8 detik/ruangan + bonus +2 detik/kill) & alur uji maju→ambil→pulang.
- [ ] Uji build **Unity WebGL** pertama di Chrome & Edge.

---

## 7. Checklist Pra-Pengumpulan (Sebelum 15 Maret 2027)

- [ ] Build WebGL jalan di Chrome dan Edge pada laptop biasa
- [ ] Tamat dari menu sampai layar akhir tanpa bantuan
- [ ] Opsi mematikan kilatan putih dan screen shake
- [ ] Trailer dan deskripsi game sesuai handbook
- [ ] Deklarasi AI dan daftar kredit aset
- [ ] Izin orang tua atau wali untuk anggota di bawah 18 tahun
- [ ] Dikirim lewat portal G4C sebelum 29 Maret, bila ikut lomba
