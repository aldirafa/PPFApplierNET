<p align="center">
  <img src="assets/readme/banner.svg" width="100%" alt="PPFApplierNET: patch PlayStation disc images without touching the original. A PPF record writes three new bytes at offset 0x10.">
</p>

<p align="center">
  <a href="https://github.com/aldirafa/PPFApplierNET/releases/latest"><img src="https://img.shields.io/github/v/release/aldirafa/PPFApplierNET?label=download&color=2B4C7E" alt="Latest release"></a>
  <a href="https://github.com/aldirafa/PPFApplierNET/actions/workflows/ci.yml"><img src="https://github.com/aldirafa/PPFApplierNET/actions/workflows/ci.yml/badge.svg" alt="CI status"></a>
  <img src="https://img.shields.io/badge/macOS_14+-Apple_Silicon-2B4C7E" alt="Platform: macOS 14 or later on Apple Silicon">
  <a href="https://github.com/aldirafa/PPFApplierNET/wiki"><img src="https://img.shields.io/badge/docs-wiki-2B4C7E" alt="Wiki"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-2B4C7E" alt="License: MIT"></a>
  <a href="https://ko-fi.com/Y0F020WAJC"><img src="https://img.shields.io/badge/Ko--fi-support-ff5e5b?logo=ko-fi&logoColor=white" alt="Support on Ko-fi"></a>
</p>

PPFApplierNET applies PPF (PlayStation Patch Format) files, such as fan translations and mods, to `.bin`, `.iso` and `.img` disc images. Choose the image and one or more patches, and it writes a new, patched file next to the original.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="assets/readme/window-dark.png">
    <img src="assets/readme/window-light.png" width="580" alt="The app window with a disc image, two patches in order, and the output name filled in">
  </picture>
</p>

The interface follows your macOS language: Indonesian, or English for any other language. The [wiki](https://github.com/aldirafa/PPFApplierNET/wiki/Using-the-App) explains each step.

## What it does

- **Keeps your original safe.** The result is always a new file, and it only appears once every change is written.
- **Applies several patches at once**, in the order you choose, into one result.
- **Creates a matching `.cue` file** when the original image has one.
- **Reads PPF 1.0, 2.0 and 3.0**, and shows the patch description before you apply it.
- **Warns about a mismatch** when the patch carries a size or block check, and lets you decide whether to continue.
- **Undoes a patch** when a PPF 3.0 file includes undo data.
- **Refuses damaged patches** before writing anything.

## Get the app

You need a Mac with Apple Silicon and macOS 14 or later.

1. Download the `.zip` from the [latest release](https://github.com/aldirafa/PPFApplierNET/releases/latest) and unzip it.
2. Drag **PPFApplierNET** to Applications and open it.
3. The first time, macOS blocks the app because it is not notarized by Apple. To allow it, open **System Settings > Privacy & Security** and click **Open Anyway**.

To build it yourself instead, install the [.NET 11 SDK](https://dotnet.microsoft.com/download) and run this. The result is `dist/PPFApplierNET.app`.

```bash
./scripts/build-app.sh
```

## Tested against the original

The patching code is a VB.NET port of ApplyPPF3.c. The tests compile that C code and check that both produce identical files, byte for byte. The same comparison passed on a real 541 MB game with two PPF 3.0 patches of more than 700,000 changes each.

```bash
dotnet test
```

The comparison tests need a C compiler and are skipped without one.

## Limits

- Real-game testing covers PPF 3.0 only. PPF 1.0, PPF 2.0 and undo are tested with generated patches.
- Undo works on one patch at a time.

## Credits

- Icarus/Paradox wrote ApplyPPF3.c, and Hu Kares added its big-endian support. A copy with one memory fix is in [`tests/reference`](tests/reference) for the comparison tests.
- [PPFApplier](https://github.com/victoraldecoa/PPFApplier) by Victor Maia Aldecoa is the Intel Mac app that inspired this one.

Released under the [MIT license](LICENSE). Project notes, in Indonesian: [progress](docs/PROGRESS.md) and [file format](docs/FORMAT-PPF.md).
