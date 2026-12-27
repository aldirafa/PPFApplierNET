# Development

You need the .NET 11 SDK. The comparison tests also need a C compiler; on a Mac it comes with the Xcode Command Line Tools.

| Task | Command |
|---|---|
| Run the app | `dotnet run --project src/PPFApplierNET` |
| Run all tests | `dotnet test` |
| Build the Mac app | `./scripts/build-app.sh` |

## Layout

| Path | Content |
|---|---|
| `src/PPFApplierNET.Core` | Patching code, with no user interface |
| `src/PPFApplierNET` | The Avalonia app |
| `tests/PPFApplierNET.Core.Tests` | Core tests, including the comparison with the C code |
| `tests/PPFApplierNET.Tests` | Window tests that run without a screen |
| `tests/reference` | The C code used for the comparison |

## Using the core library

```vb
Imports PPFApplierNET.Core

Using patch As New PpfPatch("patch.ppf")
    Console.WriteLine(patch.Description)
End Using

Dim warnings = PpfApplier.Check("game.bin", "patch.ppf")
If warnings = PpfWarnings.None Then
    PpfApplier.Apply("game.bin", "patch.ppf", "game (patched).bin")
End If
```

To apply several patches in order, and create a `.cue` file for the result:

```vb
PpfApplier.Apply("game.bin", {"first.ppf", "second.ppf"}, "game (patched).bin", acceptedPatches:={})
Dim cue = CueSheet.CreateFor("game.bin", "game (patched).bin")
```

- `Apply` and `Undo` throw `PpfValidationException` on a mismatch, unless `ignoreWarnings` is `True`. With several patches, list the ones to apply anyway in `acceptedPatches`.
- Damaged patches throw `PpfFormatException`.
- Both exceptions name the patch in `PatchPath`.
- An existing output file is never overwritten.
- Both methods accept an `IProgress(Of Double)` and a `CancellationToken`.

## Releasing

Publish a release on GitHub with a new tag such as `v1.2.3`. The Release workflow runs the tests, builds the app with that version, and attaches `PPFApplierNET-1.2.3-macos-arm64.zip` to the release a few minutes later. If the workflow fails, the release stays up without the file.

Local builds use `<Version>` in `src/PPFApplierNET/PPFApplierNET.vbproj`. To choose another version, pass it to the script: `./scripts/build-app.sh 1.2.3`.
