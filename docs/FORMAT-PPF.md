# Format file PPF

Semua angka disimpan little endian. Posisi dihitung dari awal file, mulai dari 0.

## Awal file (semua versi)

| Posisi | Panjang | Isi |
|---|---|---|
| 0 | 5 | `PPF10`, `PPF20`, atau `PPF30` (kita cukup cek 4 huruf pertama) |
| 5 | 1 | Metode encoding, tidak dipakai |
| 6 | 50 | Deskripsi, sisanya diisi spasi |

## Lanjutan per versi

**PPF1:** record langsung mulai di posisi 56.

**PPF2:**

| Posisi | Panjang | Isi |
|---|---|---|
| 56 | 4 | Ukuran image asli |
| 60 | 1024 | Blok validasi, dicocokkan dengan image di `0x9320` |
| 1084 | | Record mulai |

**PPF3:**

| Posisi | Panjang | Isi |
|---|---|---|
| 56 | 1 | Jenis image: 0 = BIN, 1 = GI |
| 57 | 1 | Ada blok validasi? |
| 58 | 1 | Ada data undo? |
| 59 | 1 | Tidak dipakai |
| 60 | 1024 | Blok validasi, kalau ada. Dicocokkan di `0x9320` (BIN) atau `0x80A0` (GI) |
| 60 atau 1084 | | Record mulai |

## Record

Satu record berarti "tulis data ini di posisi itu". Record berulang sampai data habis.

| Panjang | Isi |
|---|---|
| 4 (PPF1/2) atau 8 (PPF3) | Offset di image |
| 1 | Jumlah byte data, N (0 sampai 255) |
| N | Data baru |
| N | Data asli, hanya di PPF3 yang punya undo |

Contoh PPF1: `10 00 00 00 03 61 62 63` berarti tulis 3 byte `abc` di posisi 16.

## file_id.diz (opsional, PPF2 dan PPF3)

Teks keterangan di ujung file, setelah record terakhir:

1. `@BEGIN_FILE_ID.DIZ` (18 byte)
2. Teksnya
3. `@END_FILE_ID.DIZ` (16 byte)
4. Panjang teks: 4 byte di PPF2, 2 byte di PPF3
