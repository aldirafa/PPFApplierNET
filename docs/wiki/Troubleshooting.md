# Troubleshooting

## Messages

| Message | Meaning | What to do |
|---|---|---|
| Patch ini sepertinya bukan untuk image itu | The patch does not seem to match this image | See below |
| File patch ini rusak, tidak lengkap, atau bukan PPF | The patch is damaged, incomplete or not a PPF file | Download it again, and unzip it if needed |
| File .cue hanya daftar isi | A `.cue` file was chosen as the image | Choose the `.bin` file next to it |
| File hasil sudah ada | The output file already exists | Change the output name |
| Folder tidak ditemukan | The output folder does not exist | Choose another with **Folder…** |
| Tidak ada izin membaca atau menulis di lokasi itu | No permission to read or write there | Choose another folder |

## The patch does not match

The warning lists the reasons:

- **Ukuran image beda**: the image is not the size the patch expects.
- **Isi image tidak cocok**: part of the image differs. It may be another version or region, or already patched.
- **Patch menulis melewati akhir image**: the patch writes past the end of the image.

**Jangan lanjut** stops without writing anything. **Tetap lanjutkan** applies the patch anyway, but the game may not work.

Many PPF 3.0 patches contain no check at all. No warning does not prove that the image is the right one, so read the patch's own instructions.

## macOS blocks the app

The app is not notarized by Apple. A copy you build yourself opens normally. A copy downloaded from the internet is blocked at first; building from source avoids this.
