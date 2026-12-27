# Troubleshooting

## Messages

| English | Indonesian | What to do |
|---|---|---|
| … does not seem to be for this image | … sepertinya bukan untuk image ini | See below |
| … is damaged, incomplete or not a PPF patch | … rusak, tidak lengkap, atau bukan PPF | Download the patch again, and unzip it if needed |
| … is already in the list | … sudah ada di daftar | Nothing. Each patch is applied once |
| A .cue file is only a table of contents | File .cue hanya daftar isi | Choose the `.bin` file next to it |
| The output file already exists | File hasil sudah ada | Change the output name |
| A file could not be found | File tidak ditemukan | Choose the image and patches again |
| Folder not found | Folder tidak ditemukan | Choose another with **Folder…** |
| No permission to read or write there | Tidak ada izin membaca atau menulis di lokasi itu | Choose another folder |
| No .cue file was created | File .cue tidak dibuat | See [Playing the result](Using-the-App#playing-the-result) |

## The patch does not match

The warning lists the reasons:

- The image is not the size the patch expects.
- Part of the image differs. It may be another version or region, or already patched.
- The patch writes past the end of the image.

**Don't continue** (**Jangan lanjut**) stops without writing anything. **Continue anyway** (**Tetap lanjutkan**) applies the patch, but the game may not work.

Many PPF 3.0 patches contain no check at all. No warning does not prove that the image is the right one, so read the patch's own instructions.

## macOS blocks the app

The app is not notarized by Apple. A copy you build yourself opens normally, but a downloaded copy is blocked the first time.

1. Try to open the app once, then close the message.
2. Open **System Settings > Privacy & Security** and scroll to **Security**.
3. Next to the message about PPFApplierNET, click **Open Anyway** and confirm.

Only do this for a copy downloaded from the [releases page](https://github.com/aldirafa/PPFApplierNET/releases).
