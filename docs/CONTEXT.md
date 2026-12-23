# Lost in Folds — Domain Context & Glossary

Dokumen ini hanya mendefinisikan **bahasa domain (istilah, relasi, dan ambiguitas)** agar tim dan agent tidak salah tafsir antar konsep.
Tidak berisi jadwal, rasional keputusan, atau spesifikasi angka (lihat [SSOT.md](SSOT.md), [adr/README.md](adr/README.md), dan [PLAN.md](PLAN.md)).

---

## Istilah Inti

| Istilah | Definisi | Sumber | Hindari Sinonim / Catatan |
|---|---|---|---|
| **Lost in Folds** | Judul game ini; sekuel naratif dari *Lost in Transit* yang berlatar di dalam buku sketsa terbengkalai. | GDD hal. 1, 4 | — |
| **Kimi** | Protagonis utama; masinis kereta antar-dimensi dari *Lost in Transit* yang terdampar di dunia kertas. | GDD hal. 4, 18 | — |
| **Reamfall** | Desa aman tempat Kimi kembali setelah run, dihuni karakter kertas yang "terbuang". | GDD hal. 3, 16, 31 | Jangan pakai *NewMargin* (typo di GDD hal. 12). |
| **Run** | Satu siklus penuh dari desa → maju melewati ruangan → mengambil komponen → lari pulang dari Penghapus → kembali ke desa atau gagal. | MVP hal. 2 | Bedakan dari *Halaman/Ruangan*. |
| **Halaman / Ruangan** | Satu ruang peta permainan yang merepresentasikan satu lembar halaman buku. | GDD hal. 15; MVP hal. 1–2 | — |
| **Ruang Harta Samping** | Ruangan opsional di samping jalur pulang yang berisi banyak **Kertas**, tetapi memakan waktu pelarian. | MVP hal. 1–2 | — |
| **Jalan Pintas Sobek** | Dinding/batas tipis yang dapat disobek (`E`) untuk membuka jalur alternatif (Tier B). | MVP hal. 1–3; GDD hal. 17 | — |
| **Komponen** | Objek kunci di ujung lantai/run yang memicu **Penghapus** saat diambil. (Dalam visi penuh GDD merujuk 3 bagian *Alat Recall*.) | MVP hal. 2; GDD hal. 13 | Pada Tier A–B jangan asumsikan butuh crafting 3 bahan. |
| **Penghapus** (*The Eraser*) | Kekuatan penghapus yang melahap ruangan dari belakang saat fase pulang (bukan musuh yang bisa dibunuh). | MVP hal. 2; GDD hal. 22 | Bedakan dari **The Editor** (boss visi penuh). |
| **Amukan Penghapus** | Run final eskalasi Penghapus khusus Tier C (bisa dipangkas #1). | MVP hal. 1, 4 | — |
| **Kertas** | Satu-satunya bahan ekonomi di Tier A–C untuk memulihkan warga desa; hilang jika run gagal. | MVP hal. 1–2 | Dalam GDD disebut *Fine Paper* bersama *Scrap Metal* & *Pure Ink* (keduanya dipotong). |
| **Warga Pulih** | Penduduk desa yang sudah dipulihkan dengan **Kertas**; statusnya permanen walau run berikutnya gagal, dan memberi upgrade kepada pemain. | MVP hal. 1–2 | Merepresentasikan tema *Bounce Back* & *Everyone Belongs Here*. |
| **Tebasan Penggaris** (*Ruler Blade*) | Serangan jarak dekat klik kanan (`RMB`, Tier B) yang memantulkan proyektil tinta musuh. | MVP hal. 1, 3; GDD hal. 10 | **Bukan** mekanik *Parry* terpisah (`Shift`) di jalur Medieval GDD. |
| **Pistol Paku** (*Staple Pistol*) | Serangan utama jarak jauh klik kiri (`LMB`, Tier A). | MVP hal. 1, 3; GDD hal. 9 | — |
| **Darah Diegetic** | Representasi kesehatan Kimi tanpa angka/bar HP, melalui pudarnya warna karakter dan efek vinyet layar. | GDD hal. 4, 10–11, 24 | — |
| **The Editor** | Antagonis/boss utama di visi penuh GDD (sosok pencipta yang diliputi keraguan diri). **Di luar scope Tier A–C.** | GDD hal. 22–23, 29 | — |

---

## Relasi Konsep Inti

- **Run** terdiri dari dua fase: **Maju** (Penghapus nonaktif, pintu tidak mengunci) → **Pulang** (dipicu pengambilan **Komponen**, **Penghapus** aktif).
- Mengalahkan musuh saat fase **Pulang** menunda **Penghapus** (lihat [ADR-0004](adr/0004-eraser-chase-with-kill-stall.md)).
- **Gagal** dalam run menghapus **Kertas** yang sedang dibawa, tetapi **tidak** membatalkan **Warga Pulih** (lihat [ADR-0003](adr/0003-single-resource-and-villager-upgrades.md)).
- **Tebasan Penggaris** (`RMB`) hanya ada di Tier B dan menggantikan kebutuhan mekanik **Parry** (`Shift`) dari GDD (lihat [ADR-0005](adr/0005-pause-key-p-and-rmb-reflect-slash.md)).

---

## Ambiguitas yang Sudah Diselesaikan

- **Nama desa:** GDD menggunakan *Reamfall* secara konsisten kecuali satu kemunculan *NewMargin* (hal. 12). Ditetapkan: **Reamfall**.
- **Target GGJ:** GDD menulis *GGJ Next 2026*, sedangkan Rencana MVP (23 Des 2026) menulis *GGJ Next 2027* (deadline 15 Mar 2027). Ditetapkan: **GGJ Next 2027**.
- **"Parry" vs "Tebasan Pantul":** GDD mendefinisikan *Parry* sebagai fitur eksklusif Medieval dengan tombol `Shift`. Di scope aktif tidak ada *Parry* `Shift` maupun jalur Medieval/Tech; yang ada adalah **Tebasan Penggaris** (`RMB`) untuk memantulkan tinta.

---

## Ambiguitas Terbuka (`needs confirmation`)

- Identitas pasti 3 warga yang muncul di Tier B (apakah memakai Gram, Patch, dan Tally dari GDD atau nama lain) — `needs confirmation`.
- Apakah **Komponen** yang diambil tiap run di Tier A–B diberi nama spesifik dari GDD (*Recall Core*, *Signal Sheet*, *Frequency Needle*) atau nama generik — `needs confirmation`.
- Keterkaitan spesifik kecelakaan kereta *Lost in Transit* (apakah Kimi sendirian atau bersama kru/penumpang) — `needs confirmation`.
