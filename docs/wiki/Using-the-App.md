# Using the App

The interface is in Indonesian. This page gives each label with its meaning.

## Apply a patch

1. Next to **Image game** (game image), click **Pilih…** (choose) and select the `.bin`, `.iso` or `.img` file. Don't choose the `.cue` file.
2. Next to **Patch**, click **Pilih…** and select the `.ppf` file. Its version and description appear below.
3. Check the name under **Simpan hasil sebagai** (save result as). **Folder…** changes where it is saved.
4. Click **Pasang patch** (apply patch).

You can also drag both files onto the window.

When it finishes, **Buka folder** opens the folder with the result. **Hentikan** (stop) cancels while it is working, and leaves no file behind.

## Apply several patches

Apply them one at a time, in the order the patch author gives. Use the result of each step as the image for the next.

## Undo a patch

This works only with PPF 3.0 patches that include undo data. For those, a checkbox appears: **Kembalikan image yang sudah di-patch ke versi asli** (return the patched image to the original).

1. Choose the patched image and the same patch.
2. Tick the checkbox.
3. Click **Kembalikan ke asli** (return to original).

If changes in the patch overlap, undo may not restore the exact original. Keep your original image.

## Playing the result

A `.cue` file names the `.bin` it belongs to, and the patched file has a new name. Copy the original `.cue`, open the copy in a text editor, and change the name on the `FILE` line:

```
FILE "Game (patched).bin" BINARY
```
