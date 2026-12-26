# PPFApplierNET

Aplikasi untuk memasang patch PPF (PlayStation Patch Format) ke image game. Ditulis dengan VB.NET dan Avalonia.

**Status:** core dan GUI jalan, belum ada paket rilis. Lihat [docs/PROGRESS.md](docs/PROGRESS.md).

## Menjalankan

Butuh .NET SDK 11.

```bash
dotnet run --project src/PPFApplierNET
```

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
