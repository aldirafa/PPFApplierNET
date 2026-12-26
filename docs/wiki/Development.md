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

- `Apply` and `Undo` throw `PpfValidationException` on a mismatch, unless `ignoreWarnings` is `True`.
- Damaged patches throw `PpfFormatException`.
- An existing output file is never overwritten.
- Both methods accept an `IProgress(Of Double)` and a `CancellationToken`.

## Mac app version

Set `<Version>` in `src/PPFApplierNET/PPFApplierNET.vbproj` before building.
