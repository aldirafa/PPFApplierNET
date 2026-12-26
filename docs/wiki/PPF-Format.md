# PPF Format

All numbers are little endian. Positions count from the start of the file, beginning at 0.

## Header, all versions

| Position | Size | Content |
|---|---|---|
| 0 | 5 | `PPF10`, `PPF20` or `PPF30`. The app checks the first four characters |
| 5 | 1 | Encoding method, not used |
| 6 | 50 | Description, padded with spaces |

In PPF 1.0, the records start at 56.

## PPF 2.0

| Position | Size | Content |
|---|---|---|
| 56 | 4 | Size of the original image |
| 60 | 1024 | Validation block, compared with the image at `0x9320` |
| 1084 | | Records start |

## PPF 3.0

| Position | Size | Content |
|---|---|---|
| 56 | 1 | Image type: 0 is BIN, 1 is GI |
| 57 | 1 | Whether there is a validation block |
| 58 | 1 | Whether there is undo data |
| 59 | 1 | Not used |
| 60 | 1024 | Validation block, if present, compared at `0x9320` (BIN) or `0x80A0` (GI) |
| 60 or 1084 | | Records start |

## Records

Each record says "write these bytes at this position".

| Size | Content |
|---|---|
| 4 in PPF 1.0 and 2.0, 8 in PPF 3.0 | Offset in the image |
| 1 | Number of bytes, N |
| N | New bytes |
| N | Original bytes, only in PPF 3.0 with undo data |

For example, the PPF 1.0 record `10 00 00 00 03 61 62 63` writes `abc` at offset 16.

## file_id.diz

PPF 2.0 and 3.0 files can end with a text note:

1. `@BEGIN_FILE_ID.DIZ`
2. The text
3. `@END_FILE_ID.DIZ`
4. The text length: 4 bytes in PPF 2.0, 2 bytes in PPF 3.0
