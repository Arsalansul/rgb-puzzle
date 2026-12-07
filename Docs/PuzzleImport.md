# Local puzzle creation

Main Menu → From image imports PNG/JPEG locally. Presets: 10, 16, 32, 64; custom dimensions: 1–128 on each axis. Source files are limited to 20 MiB, 8192 per side and 16 million pixels before decoding. The importer averages source areas, crops without stretching and composites transparency onto white. Crop sliders select the crop position. Presets select square grids; the proportions toggle derives the other dimension from the source (rounded to whole cells).

`ImagePuzzleConverter` is independent of UI/file access. `IImageFilePicker` isolates the platform adapter. Native dialogs are supplied for the Editor and Windows standalone; other desktop platforms can use the local-path field. Mobile/WebGL pickers are not implemented. EXIF orientation is not applied separately.

## State and storage

- `PuzzleDefinition`: immutable RGB bytes 0–100, width, height; SHA-256 ID derived from dimensions and colors. Row-major, bottom-left origin, RGB channel order.
- `GameProgress`: session ID, puzzle reference and mutable player channels 0–100.
- `ProgressRepository`: GZip binary v2 files in `persistentDataPath/puzzles/<content-id>.rgb` and `sessions/<session-id>.rgb`.
- Puzzle payload: int32 version (2), int32 width, int32 height, RGB bytes. Integers are little-endian.
- Session payload: int32 version (2), 32-byte puzzle hash, RGB state bytes.
- `progress-v2.json` selects the latest session for Continue. Files use temporary writes and previous-snapshot `.bak` recovery.
- Original images are not required after creation and are not uploaded or copied into the library.
- Legacy `progress-v1.json` is read only when no v2 pointer exists. Target RGBA 0–255 is quantized to RGB 0–100; existing player values are preserved. Saving writes v2 without deleting the original.
- Multiple sessions remain on disk; the UI currently exposes only Continue for the latest session, not a gallery or save-slot selector.

Future rooms should reuse immutable puzzle IDs and the existing `IPaintCommandProcessor` / `PaintStrokeCommand` boundary. A server-authoritative processor can order additive commands and distribute snapshots/deltas. This implementation contains no networking, room service, replication or permissions. Do not equate content identity with room/session identity.

Validation covers conversion, crop, quantization, immutable IDs, limits, migration and save recovery. Runtime checks cover 32×16 import/preview/launch, square cells, localization, save and return to menu. Synthetic tests use temporary storage; runtime checks back up and restore the active save.
