# ADR-0007: Pure C# EDA Event Bus & Repository Pattern over DOTS/ECS

**Date**: 2026-12-23
**Status**: accepted
**Deciders**: Tim Lost in Folds (engineering & architecture)

## Context

Lost in Folds membutuhkan alur komunikasi lintas sistem (Dungeon, Eraser, Combat, Player, Village, Audio, dan UI) yang longgar (*loosely coupled*) serta persistensi progres warga desa yang mudah diuji di EditMode. Proyek ini memiliki jadwal MVP 8 minggu, jumlah entitas per ruangan kecil (puluhan proyektil/musuh, bukan ribuan), dan menargetkan **Unity WebGL** di Chrome & Edge pada laptop biasa.

## Decision

Gunakan **Pure C# Event-Driven Architecture (`GameEventBus` + `readonly struct` events)** dan **Repository Pattern (`IVillageSaveRepository` + `PlayerPrefsVillageSaveRepository` / `InMemoryVillageSaveRepository`)** sebagai arsitektur inti, alih-alih mengadopsi Unity DOTS/ECS.

## Alternatives Considered

### Alternative 1: Unity DOTS/ECS (`Entities`, `Burst`, `Jobs`)
- **Pros**: Throughput data sangat tinggi untuk simulasi ribuan entitas dan tata letak memori *cache-friendly*.
- **Cons**: Kurva belajar tinggi, dukungan **Unity WebGL** untuk multithreading/Burst Jobs terbatas dan rawan overhead ukuran build, serta boilerplate berat untuk game 2.5D dengan jumlah entitas kecil.
- **Why not**: Over-engineering untuk scope 8 minggu dan tidak memberi keuntungan performa nyata pada target WebGL.

### Alternative 2: Direct MonoBehaviour References / Singleton Global
- **Pros**: Cepat ditulis untuk prototipe awal dengan sedikit file.
- **Cons**: Ketergantungan silang ketat antara UI, Audio, Combat, dan Village; sulit diuji di EditMode tanpa scene Unity; rawan regresi saat menambah subscriber baru.
- **Why not**: Membuat refaktor horizontal slice rapuh dan mempersulit isolasi tes domain.

## Consequences

### Positive
- Sistem seperti `GameEventAudioBridge` dan `ScreenShakeController` cukup berlangganan `IEventBus` tanpa mengenal internal `Player`, `Combat`, `Enemies`, atau `Eraser`.
- `readonly struct` events dengan snapshot list saat `Publish` aman dari `InvalidOperationException` (re-entrant safe) dan menghindari boxing GC.
- `IVillageSaveRepository` memungkinkan unit test EditMode memakai `InMemoryVillageSaveRepository` tanpa menyentuh `PlayerPrefs` browser.
- Tetap ringan dan sepenuhnya kompatibel dengan **Unity WebGL**.

### Negative
- Ada sedikit boilerplate untuk mendefinisikan struct event baru dan mengelola `OnEnable` / `OnDisable` (atau token `IDisposable`).
- Alur eksekusi menjadi lebih implisit dibanding pemanggilan metode langsung, sehingga perlu konvensi penamaan event yang jelas.

### Risks
- Risiko *memory leak* / *dangling subscription* jika subscriber lupa unsubscribe pada `OnDisable`; dimitigasi dengan mengembalikan token `IDisposable` dari `IEventBus.Subscribe<T>` serta pengujian di `GameEventBusTests`.
- Risiko ketergantungan sirkular antar namespace event; dimitigasi dengan menjaga `GameEvents.cs` di `LostInFolds.Core.Events` hanya memakai tipe dasar dan enum inti (`RunPhase`, `UpgradeType`).
