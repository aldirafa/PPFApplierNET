# Progress

Terakhir diperbarui: 26 Desember 2026

**Posisi sekarang:** Tahap 1 selesai. Berikutnya Tahap 2, GUI Avalonia.

## Tahapan

### Tahap 0: Riset (selesai)

- [x] Pelajari source PPFApplier
- [x] Cari penyebab peringatan macOS: app lama hanya untuk Intel (`x86_64`)
- [x] Buktikan VB.NET + Avalonia 12.2.2 bisa jalan di .NET 11 Arm64 (baru headless)

### Tahap 1: Core (selesai)

- [x] Baca PPF 1.0, 2.0, dan 3.0, termasuk file_id.diz
- [x] Terapkan patch
- [x] Undo untuk PPF3 yang punya data undo
- [x] Validasi ukuran, blok 1024 byte, dan patch rusak
- [x] Laporan progress dan pembatalan
- [x] Hasil sama byte per byte dengan kode C asli (memakai patch buatan)
- [ ] Coba dengan image dan patch game sungguhan

### Tahap 2: GUI Avalonia (belum)

- [ ] Pasang Avalonia di `src/PPFApplierNET` (sekarang masih Hello World)
- [ ] Pilih image, patch, dan lokasi hasil
- [ ] Tampilkan info patch: versi, deskripsi, file_id.diz
- [ ] Jelaskan peringatan, lalu beri pilihan lanjut atau batal
- [ ] Progress bar dan tombol batal
- [ ] Undo

### Tahap 3: Rilis (belum)

- [ ] Bungkus jadi `.app` Arm64
- [ ] Ikon
- [ ] Tentukan lisensi project

## Peta project

| Lokasi | Isi |
|---|---|
| `src/PPFApplierNET.Core` | Logika patch, tanpa GUI |
| `src/PPFApplierNET` | Aplikasi, calon GUI |
| `tests/PPFApplierNET.Core.Tests` | Tes otomatis |
| `tests/reference` | Kode C asli sebagai pembanding |

Di dalam Core:

- `PpfPatch.vb` membaca file patch.
- `PpfApplier.vb` berisi `Check`, `Apply`, dan `Undo`.
- `PpfTypes.vb` berisi tipe data, peringatan, dan jenis error.

## Keputusan

| Keputusan | Alasan |
|---|---|
| Image asli tidak pernah diubah, hasilnya file baru | Versi lama menimpa langsung, jadi gagal di tengah berarti image rusak |
| File hasil yang sudah ada tidak ditimpa | Mencegah file hilang tanpa sengaja |
| Seluruh patch dibaca dulu sebelum menulis | Patch rusak ketahuan sejak awal |
| Patch tidak cocok ditolak, kecuali `ignoreWarnings:=True` | Pengganti pertanyaan "continue? (y/n)" yang tidak terlihat di GUI |
| Saat undo, blok validasi dicek pada hasilnya | Blok itu berasal dari image asli, bukan yang sudah di-patch |
| Core dipisah dari GUI | Bisa dites tanpa membuka jendela |

## Bug kode C asli yang tidak ikut diport

- File gagal dibuka dilaporkan sebagai sukses oleh GUI lama.
- Patch terpotong bisa membuat loop yang nyaris tidak berhenti.
- `desc[50]=0` menulis 1 byte di luar array. Di tes kita ini merusak pointer file image dan membuat patch PPF1 crash. Salinan di `tests/reference` memakai `desc[51]` supaya bisa jadi pembanding; hanya itu yang diubah.
- Offset PPF1/PPF2 dibaca sebagai bilangan bertanda, jadi salah di atas 2 GB.

## Batasan yang diketahui

- Undo berjalan dari record pertama ke terakhir, sama seperti versi C. Kalau ada record yang bertumpuk, hasilnya bisa tidak kembali persis ke asli.
- Undo tidak mengecilkan image yang sempat membesar karena patch.
