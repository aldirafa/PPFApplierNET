# Using the App

The interface follows your macOS language: Indonesian, or English for any other language. To choose the language for this app only, open **System Settings > General > Language & Region > Applications**, click **+** and add PPFApplierNET.

## Apply patches

1. Next to **Game image**, click **Choose…** and select the `.bin`, `.iso` or `.img` file. Don't choose the `.cue` file.
2. Above the patch list, click **Add…** and select one or more `.ppf` files. The version and description of each appear in the list.
3. Check the name under **Save result as**. **Folder…** changes where it is saved.
4. Click **Apply patch**.

You can also drag the files onto the window.

When it finishes, **Open folder** shows the result. **Stop** cancels while it is working, and leaves no file behind.

## Apply several patches

Patches are applied from top to bottom into one result. Follow the order the patch author gives, and use **↑** and **↓** to change it. **✕** removes a patch from the list.

Each patch must match either the original image or the image with the earlier patches applied. If one matches neither, the app names it and asks whether to continue.

## Undo a patch

This works with one patch at a time, and only with PPF 3.0 patches that include undo data. For those, a checkbox appears: **Return a patched image to the original**.

1. Choose the patched image and the same patch.
2. Tick the checkbox.
3. Click **Return to original**.

If changes in the patch overlap, undo may not restore the exact original. Keep your original image.

## Playing the result

A `.cue` file names the `.bin` it belongs to. If the folder of the original image has a `.cue` file for it, the app creates a matching one for the result. Open that `.cue` file in your emulator.

No `.cue` file is created when:

- the original image has none
- a `.cue` file with the new name already exists
- the game has other track files that are not in the output folder

To make one yourself, copy the original `.cue`, open the copy in a text editor, and change the name on the `FILE` line:

```
FILE "Game (patched).bin" BINARY
```
