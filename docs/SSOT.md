# Lost in Folds — Single Source of Truth (SSOT)

Dokumen ini adalah **rujukan tunggal spesifikasi game aktif** hasil konsolidasi:
1. *Lost in Folds — Rencana MVP dan Backup* (23 Des 2026 · Drays) — **prioritas tertinggi**
2. *Lost in Folds — GDD Versi Konsolidasi* (32 hal.) — *sumber detail pendukung & arah visi*

> Untuk istilah domain lihat [CONTEXT.md](CONTEXT.md). Untuk alasan di balik keputusan lihat [adr/README.md](adr/README.md). Untuk jadwal & gerbang keputusan lihat [PLAN.md](PLAN.md).

---

## 1. Metadata Proyek

| Atribut | Nilai Terkunci | Status |
|---|---|---|
| Judul | *Lost in Folds* | `[FINAL]` |
| Genre & Visual | 2.5D Paper-Craft Action Roguelite (*Paper Mario* / *Fundamental Paper Education* look) | `[FINAL]` |
| Event & Deadline | **GGJ Next 2027** — pengumpulan **15 Maret 2027** | `[FINAL]` |
| Engine | Unity **6000.3.8f1** (`URP 17.3.0`, `Input System 1.18.0`, `Test Framework 1.6.0`, `uGUI 2.0.0`, `AI Navigation 2.0.10`, `Timeline 1.8.10`) | `[FINAL]` |
| Platform Utama | **Unity WebGL** (Chrome & Edge, laptop biasa) — lihat [ADR-0002](adr/0002-unity-webgl-primary-target.md) | `[FINAL]` |
| Tema Utama | **Bounce Back** (pelengkap: *Everyone Belongs Here*) | `[FINAL]` |
| Target Usia | 13+ (Teen) · catatan: peserta ≤18 tahun butuh izin ortu/wali & link browser | `[FINAL]` |
| Kepatuhan AI | AI tidak membuat desain, cerita, atau gameplay; wajib cek handbook G4C & deklarasi pemakaian AI | `[FINAL]` |

---

## 2. Core Loop Aktif (MVP)

Satu run terdiri dari 6 langkah berurutan:
1. **Maju:** Ruangan tidak mengunci pintu dan Penghapus belum aktif. Pemain mengingat jalur.
2. **Ambil komponen:** Penghapus muncul dan melahap **1 ruangan tiap 8 detik**.
3. **Pulang:** Setiap musuh yang dikalahkan menahan Penghapus **+2 detik** (dengan batas waktu tambahan per ruangan). Bertarung atau kabur adalah keputusan risiko.
4. **Godaan:** Ruang harta di samping jalur pulang berisi banyak **Kertas**, tetapi memakan waktu.
5. **Berhasil:** Kertas memulihkan warga desa; warga memberi upgrade (**dodge lebih cepat**, **HP lebih tebal**, atau **damage naik**).
6. **Gagal:** Kertas yang dibawa hilang; warga yang sudah pulih **tetap ada**.

**Prinsip balancing awal:** Pemain yang berlari terus dari titik ambil komponen harus selamat dengan sisa waktu tipis.

---

## 3. Input Mapping Aktif

Lihat [ADR-0005](adr/0005-pause-key-p-and-rmb-reflect-slash.md).

| Input | Aksi | Tier |
|---|---|---|
| `WASD` | Gerak (8 arah, tanpa sprint/stamina) | A |
| Mouse, Klik Kiri (`LMB`) | Bidik bebas, tembak **Pistol Paku** | A |
| Klik Kanan (`RMB`) | **Tebasan Penggaris** yang memantulkan proyektil tinta | B |
| `Space` | Dodge (dengan i-frames) | A |
| `E` | Interaksi, sobek jalan pintas | A / B |
| `P` | Jeda (menghentikan simulasi dunia termasuk Penghapus) | A |

---

## 4. Parameter Tuning Awal (Taruh di ScriptableObject)

> Tag `[TBH]` = *To Be Tuned / Handled* saat playtest. Jangan di-hardcode di MonoBehaviour.

### Pemain & Pergerakan (dari GDD)
| Parameter | Nilai Awal | Status |
|---|---|---|
| Kecepatan gerak | ±5 unit/detik (konstan) | `[TBH]` |
| Penalti gerak melee | −30% selama durasi ayunan | `[TBH]` |
| Dodge durasi | ±0.25 detik | `[TBH]` |
| Dodge i-frames | ±0.2 detik sejak tombol ditekan | `[TBH]` |
| Dodge jarak | ±3 unit | `[TBH]` |
| Dodge cooldown | ±0.6 detik | `[TBH]` |
| Hitstop | 0.05 detik saat serangan mengenai musuh | `[TBH]` |
| HP internal | ±100 (diegetic, tanpa bar/angka) | `[TBH]` |
| Regen HP otomatis | Mulai setelah ±4 detik tanpa serangan; penuh dalam ±6 detik | `[TBH]` |

### Penghapus (dari Rencana MVP)
| Parameter | Nilai Awal | Status |
|---|---|---|
| Kecepatan melahap | 1 ruangan tiap **8 detik** | `[TBH]` |
| Bonus waktu per kill | **+2 detik** (dengan batas cap per ruangan) | `[TBH]` |
| Peringatan akhir | Fade putih + suara gesekan karet Penghapus pada ±2 detik terakhir (Tier B) | `[TBH]` |

### Senjata & Musuh Aktif
| Entitas | Tier | Perilaku Inti | Catatan |
|---|---|---|---|
| **Pistol Paku** (*Staple Pistol*) | A | Jarak jauh, free-aim, tanpa amunisi terbatas (dibatasi fire rate) | Ref GDD: damage awal ±18 `[TBH]` |
| **Tebasan Penggaris** (*Ruler Blade*) | B | Jarak dekat, memantulkan proyektil tinta | Ref GDD: damage awal ±20 `[TBH]` |
| **Ink Blob** | A | Melompat pelan ke pemain, menembak 1 bola tinta jarak menengah | HP & damage ditetapkan Minggu 1 |
| **Scrap Skitter** | B | Kumbang kertas kecil, gerak zig-zag cepat lalu menerjang | HP & damage ditetapkan Minggu 1 |
| **Staple Hound** | B | Anjing karton berahang stapler, mengejar lurus & menggigit dekat | Urutan pangkas #5 |

### Efek Status (Referensi GDD — opsional jika diperlukan)
| Status | Efek |
|---|---|
| *Ink Burn* | 5 dmg/dtk selama 3s, tunda regen HP |
| *Slowed* | −40% kecepatan gerak selama 2.5s |
| *Creased / Stun* | Tidak bisa bergerak/menyerang 1s, +20% damage berikutnya |

---

## 5. HUD, Aksesibilitas & Arah Visual/Audio

### HUD Minimalis & Diegetic
Lihat [ADR-0006](adr/0006-diegetic-hp-and-no-minimap-hud.md).
- **Kesehatan:** 100% diegetic — 4 tahap pudar warna Kimi + vinyet layar:
  1. `100–76%`: warna cerah penuh, layar bersih
  2. `75–51%`: warna memudar sedikit, goresan pensil tipis di tepi layar
  3. `50–26%`: pucat seperti sketsa, vinyet abu-abu, detak jantung pelan
  4. `25–1%`: nyaris putih/transparan, tepi layar gelap pekat berdenyut
- **Indikator Penghapus:** efek visual/tepi layar + suara gesekan (Tier B).
- **Posisi Ruangan:** nomor halaman tipografi mesin tik (mis. `Page 04`), tanpa minimap rumit.
- **Aksesibilitas (Wajib Sebelum Submit):** opsi mematikan **kilatan putih** dan **screen shake**.

### Palet Warna Resmi (Inspirasi *Fundamental Paper Education*)
| Peran | Nama | Hex |
|---|---|---|
| Latar kertas utama | Warm Cream | `#F4EBDD` |
| Karton & bayangan | Kraft Tan | `#C9A882` |
| Tinta & garis tepi | Charcoal Ink | `#2B2B2B` |
| Bahaya & koreksi | Editor Red | `#C0392B` |
| Aksen teknologi / dingin | Slate Blue | `#7A8DA6` |

### Arah Animasi & Audio
- **Animasi:** gaya cut-out 2D ber-frame patah ringan (12–15 fps feel) + *paper flip* 180°.
- **BGM:** melancholic J-Pop (desa/ending), instrumental akustik minimalis (dungeon), alt-rock bertempo cepat (klimaks/Amukan Penghapus jika masuk Tier C).
- **SFX kunci:** langkah di karton, desis dodge, bunyi stapler mekanis, tebasan penggaris, *page flip*, sobek kertas, gesekan karet Penghapus.

---

## 6. Referensi Lore Ringkas (Di Luar Scope Mekanik Act II–III)

- **Protagonis:** Kimi, masinis kereta antar-dimensi dari semesta *Lost in Transit* yang terlempar ke buku sketsa terbengkalai.
- **Desa:** *Reamfall* (catatan: GDD hal. 12 menyebut *NewMargin* — dianggap typo, gunakan *Reamfall*).
- **Warga/NPC (referensi untuk 1–3 warga di Tier A/B):** Gram (Tetua/Arsip), Patch (Kolektor), Tally (Penjaga Gerbang), Blacksmith (Pengrajin), The Bookmark (Penjaga Checkpoint — *visi penuh*).
- **Visi Penuh (Ditunda / Post-Jam):** Act II (*Margins of Doubt*), Act III (*The Printworks*), Boss *The Editor* (2 fase), dua ending (*Return* / *Stay*), *Origami Wasp*, *Torn Wretch*.

---

## 7. Daftar Larangan Scope (Non-Goals Aktif)

**Tidak dibuat di tingkat mana pun (A, B, maupun C):**
- Skill tree (Tech vs Medieval)
- Parry terpisah (`Shift`)
- Ganti senjata / 4 senjata penuh
- Mini-boss & Boss *The Editor*
- Bahan kedua/ketiga (Logam, Tinta)
- Inventori (12 slot) & Peti (*Chest*)
- Consumable (*Paper Bandage*, *Ink Reserve*)
- Fast travel (*Bookmark*)
- Dua ending (*Return* / *Stay*)
- Voice-over
- Act II & Act III

---

## 8. Pertanyaan Terbuka (`[NEEDS CONFIRMATION]`)

1. Nilai final HP & damage untuk **Ink Blob**, **Scrap Skitter**, dan **Staple Hound** (target Minggu 1).
2. Batas maksimum tambahan waktu (cap) per ruangan untuk bonus **+2 detik per kill**.
3. Jumlah Kertas yang dibutuhkan untuk memulihkan warga 1, 2, dan 3.
4. Mana saja 3 warga yang tampil di Tier B (mis. Gram, Patch, Tally) — perlu keputusan tim.
5. Status usia seluruh anggota tim (menentukan kebutuhan izin ortu/wali & syarat link browser G4C).
6. Detail kanon *Lost in Transit* (apakah ada penumpang lain di gerbong, status fisik kereta) jika ingin disentuh di panel cerita.
