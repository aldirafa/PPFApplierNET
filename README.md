# PPFApplierNET

Aplikasi untuk memasang patch PPF (PlayStation Patch Format) ke image game. Ditulis dengan VB.NET dan Avalonia.

**Status:** sudah bisa dipakai di Mac Apple Silicon, belum ada rilis publik. Lihat [docs/PROGRESS.md](docs/PROGRESS.md).

## Menjalankan

Butuh .NET SDK 11.

```bash
dotnet run --project src/PPFApplierNET
```

## Membuat aplikasi macOS

```bash
./scripts/build-app.sh
```

Hasilnya `dist/PPFApplierNET.app`, untuk Apple Silicon dengan macOS 14 atau lebih baru. Versinya diatur lewat `<Version>` di `src/PPFApplierNET/PPFApplierNET.vbproj`.

## Menjalankan tes

Tes pembanding juga butuh compiler C (`cc`, dari Xcode Command Line Tools).

```bash
dotnet test
```

## Dokumentasi

- [Progress dan keputusan](docs/PROGRESS.md)
- [Format file PPF](docs/FORMAT-PPF.md)

## Kredit

- Algoritma diport dari ApplyPPF3.c karya Icarus/Paradox, dengan dukungan big endian oleh Hu Kares.
- Idenya dari [PPFApplier](https://github.com/victoraldecoa/PPFApplier) karya Victor Maia Aldecoa.
