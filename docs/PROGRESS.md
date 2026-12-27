# Progress

Terakhir diperbarui: 27 Desember 2026

**Posisi sekarang:** Tahap 2 selesai dan core terbukti dengan game sungguhan. `.app` Arm64 sudah bisa dibuat. Repo sudah publik di [GitHub](https://github.com/aldirafa/PPFApplierNET). Versi terbaru: [v0.2.0](https://github.com/aldirafa/PPFApplierNET/releases/tag/v0.2.0). Berikutnya: mainkan hasil patch di emulator, lalu cek tarik file dan Buka folder.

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
- [x] Coba dengan image dan patch game sungguhan (lihat "Uji game sungguhan")

### Tahap 2: GUI Avalonia (selesai)

- [x] Pasang Avalonia 12.2.2 di `src/PPFApplierNET`
- [x] Pilih image, patch, dan lokasi hasil
- [x] Tampilkan info patch: versi, deskripsi, file_id.diz
- [x] Jelaskan peringatan, lalu beri pilihan lanjut atau batal
- [x] Progress bar dan tombol Hentikan
- [x] Undo
- [x] Tes otomatis untuk alur jendela
- [x] Dialog pilih file terbuka dan menyaring jenis file
- [x] Pasang patch lewat jendela dengan Final Fantasy Tactics: hasilnya sama persis dengan versi C
- [ ] Pastikan tarik file ke jendela dan Buka folder berfungsi

### Tahap 3: Rilis (selesai)

- [x] Bungkus jadi `.app` Arm64 dengan `scripts/build-app.sh`
- [x] Ikon
- [x] Lisensi: MIT
- [x] README baru, wiki di `docs/wiki`, dan CI
- [x] Repo publik di GitHub, About, dan wiki
- [x] Workflow release: `.app` otomatis dilampirkan saat release di-publish
- [x] Rilis pertama (v0.1.0) di GitHub, 27 Desember 2026

### Tahap 4: Versi 0.2.0 (selesai)

- [x] Pasang beberapa patch berurutan sekaligus
- [x] Buat file `.cue` untuk hasil patch
- [x] Bahasa Inggris dan Indonesia, mengikuti bahasa macOS
- [x] Uji dengan Final Fantasy Tactics
- [x] Rilis v0.2.0 di GitHub, 27 Desember 2026
- [ ] Mainkan hasil patch di emulator lewat `.cue` yang dibuat

## Peta project

| Lokasi | Isi |
|---|---|
| `src/PPFApplierNET.Core` | Logika patch, tanpa GUI |
| `src/PPFApplierNET` | Aplikasi GUI |
| `tests/PPFApplierNET.Core.Tests` | Tes core |
| `tests/PPFApplierNET.Tests` | Tes GUI tanpa layar |
| `assets` | Ikon: `AppIcon.svg` sumbernya, `AppIcon.icns` yang dipakai macOS |
| `docs/wiki` | Isi wiki GitHub, disalin otomatis setelah push |
| `.github` | CI, release, sinkronisasi wiki, dan tombol Sponsor |
| `scripts/build-app.sh` | Membuat `dist/PPFApplierNET.app` |
| `tests/reference` | Kode C asli sebagai pembanding |

Di dalam Core:

- `PpfPatch.vb` membaca file patch.
- `PpfApplier.vb` berisi `Check`, `Apply`, dan `Undo`.
- `CueSheet.vb` membuat `.cue` untuk hasil patch.
- `PpfTypes.vb` berisi tipe data, peringatan, dan jenis error.

Di dalam aplikasi:

- `MainWindow.axaml` berisi tampilan.
- `MainWindow.axaml.vb` menghubungkan tombol, dialog file, dan drag-and-drop.
- `MainViewModel.vb` berisi perilaku, tanpa menyentuh kontrol.
- `PatchItem.vb` berisi satu baris di daftar patch.
- `Texts.vb` berisi semua teks dalam dua bahasa.

## Uji game sungguhan

26 Desember 2026, memakai Final Fantasy Tactics (541 MB) dan dua patch PPF3 dari The Lion War of the Lions 1.02:

| Patch | Record | Waktu VB.NET | Hasil dibanding kode C |
|---|---|---|---|
| Patch utama | 742.036 | sekitar 3 detik | Sama persis |
| TLW_Movies | 731.071 | sekitar 3 detik | Sama persis |
| Utama, lalu TLW_Movies | keduanya | sekitar 7 detik | Sama persis |

Hasil gabungan juga sama persis dengan salinan yang sebelumnya di-patch di luar project ini.

27 Desember 2026: kedua patch dipasang sekali jalan dalam sekitar 4 detik. Hasilnya sama persis dengan salinan itu, dan `.cue` pasangannya dibuat dengan benar.

Yang belum teruji dengan patch sungguhan: PPF1, PPF2, blok validasi, file_id.diz, dan undo. Kedua patch di atas tidak memakainya. Hasilnya juga belum dimainkan di emulator.

## Pelajaran

- **CI hijau palsu (26 Desember 2026):** `build-app.sh` gagal di GitHub, tapi job-nya tetap hijau. Bash 3.2 bawaan macOS membaca `$VERSION…` sebagai nama variabel lain, lalu `trap ... EXIT` mengubah error itu menjadi sukses. Sekarang `trap` tidak dipakai, dan CI memeriksa bahwa `.app` benar-benar ada.
- **Tes yang kadang gagal (27 Desember 2026):** tes menutup jendela mengira patch pasti masih diproses setelah tombol diklik, padahal patch kecil bisa sudah selesai. Sekarang jendela ditutup tepat saat proses dimulai. Aplikasinya sendiri tidak bermasalah.

## Keputusan

| Keputusan | Alasan |
|---|---|
| Image asli tidak pernah diubah, hasilnya file baru | Versi lama menimpa langsung, jadi gagal di tengah berarti image rusak |
| File hasil yang sudah ada tidak ditimpa | Mencegah file hilang tanpa sengaja |
| Seluruh patch dibaca dulu sebelum menulis | Patch rusak ketahuan sejak awal |
| Patch tidak cocok ditolak, kecuali `ignoreWarnings:=True` | Pengganti pertanyaan "continue? (y/n)" yang tidak terlihat di GUI |
| Saat undo, blok validasi dicek pada hasilnya | Blok itu berasal dari image asli, bukan yang sudah di-patch |
| Nama hasil otomatis `Nama (patched)` dan bisa diganti | Bisa langsung jalan dan tidak bentrok dengan file lain |
| Teks mengikuti bahasa macOS: Indonesia, selain itu Inggris | README dan wiki berbahasa Inggris, jadi pengguna luar juga terbantu |
| Patch lanjutan boleh cocok dengan image asli atau hasil patch sebelumnya | Pembuat patch bisa memakai salah satunya, jadi tidak ada alarm palsu |
| `.cue` disalin dari milik image asli, bukan dibuat dari nol | Susunan track-nya pasti sama |
| `.cue` tidak dibuat kalau file track lain tidak ada di folder hasil | `.cue`-nya tidak akan bisa dibuka |
| Runtime .NET ikut dibungkus di `.app` | Pengguna tidak perlu memasang .NET. Gantinya, ukurannya sekitar 109 MB |
| Versi rilis diambil dari tag | Tidak perlu mengubah file project setiap rilis |
| Belum dinotarisasi | Butuh akun Apple Developer berbayar. README menjelaskan cara membukanya |
| Core dipisah dari GUI | Bisa dites tanpa membuka jendela |

## Bug kode C asli yang tidak ikut diport

- File gagal dibuka dilaporkan sebagai sukses oleh GUI lama.
- Patch terpotong bisa membuat loop yang nyaris tidak berhenti.
- `desc[50]=0` menulis 1 byte di luar array. Di tes kita ini merusak pointer file image dan membuat patch PPF1 crash. Salinan di `tests/reference` memakai `desc[51]` supaya bisa jadi pembanding; hanya itu yang diubah.
- Offset PPF1/PPF2 dibaca sebagai bilangan bertanda, jadi salah di atas 2 GB.

## Batasan yang diketahui

- Undo berjalan dari record pertama ke terakhir, sama seperti versi C. Kalau ada record yang bertumpuk, hasilnya bisa tidak kembali persis ke asli.
- Undo hanya untuk satu patch sekali jalan.
- Penyalinan image di awal belum bisa dihentikan di tengah; tombol Hentikan berlaku setelah penyalinan selesai.
- `.app` hanya ditandatangani ad hoc dan belum dinotarisasi Apple. Di Mac sendiri langsung jalan, tapi di Mac orang lain akan ditahan Gatekeeper setelah diunduh. Solusi resminya butuh akun Apple Developer berbayar.
- `.app` hanya untuk Apple Silicon, minimal macOS 14.
- Undo tidak mengecilkan image yang sempat membesar karena patch.
