# Canvas eyedropper

Implemented on `feature/eyedropper`, based on master at `9e2ecd4`. The original palette UI remains in `feature/palette` (`d06a937`), not merged into master.

- I / transparent pipette-icon button toggles one-shot sampling. Left-click on the working canvas captures exact 0–100 RGB without painting. Right-click on the canvas or Escape cancels sampling.
- C / swatch below B selects the saved full color. Left-click/drag replaces RGB; right-click/drag erases to black. R/G/B restore the existing incremental channel mode.
- Sampling only receives the canvas pointer input; viewport clipping, panning, TAB preview and modal blocks are retained. The faint reference guide and full TAB preview never supply sampled values.
- A new session starts with black as its saved color. The last sample and full-color mode are saved per puzzle session.

`EyedropperTool` owns transient picking state, `BrushPresenter` translates strokes, `EyedropperView` binds the scene buttons and Input System actions. The existing `MixedPalette` data model and v3 persistence are reused to read saves from the palette branch and preserve its three hidden slots without data loss. No palette panel or mixing sliders are included. Session v2 remains readable; v3 is still written. Older master builds cannot read v3 saves.

Scene builders: `BuildEyedropper.Build`, then `PolishEyedropper.FirstPass` and `SecondPass`, then `FixEyedropperVisuals.Apply`, on a saved BrushGym scene in Edit Mode. Backups are in `Temp/restore/eyedropper` and `Temp/restore/eyedropper-visuals`. Native uGUI, white-circle color swatches, transparent monochrome pipette sprite and existing TMP font; localized RU/EN shortcut hint. No packages added. The Russian hint was verified as three lines (one per command), without overflow, at 1095×672.

Validation: 73 EditMode tests passed (including retained save/absolute-paint/guide tests and four new eyedropper cases). `VerifyEyedropper` checked actual scene buttons and canvas pointer events, exact sampling without painting, RGB painting/erasing, channel +1, TAB/modal blocks, save roundtrip and real Input System I/Escape/C actions using a temporary keyboard. It uses an isolated session and restores the original Continue pointer in Cleanup; never skip Cleanup after stopping Play Mode. Captures: `Temp/UIReview/eyedropper-*.png`. First visual pass extended toolbar/backed the hint; second improved type size, contrast and padding. No standalone build or touch/controller-device validation.

Documentation consulted: installed uGUI UIBasicLayout, RectTransform, EventSystem, InputModules and GraphicRaycaster pages; Pipeline script, compilation/test, lifecycle and capture documentation.

Designer follow-up: `UnifyToolSelection.Build` adds the same light vertical selection marker to all five tools, removes competing gold selection cues, and left-aligns the hint with 16 px horizontal panel padding at unchanged 22 px type. No I label is added to the pipette. `VerifyEyedropper.Selection` passed all five states with exactly one marker enabled and three non-overflowing hint lines. All 73 EditMode tests passed again. Capture: `Temp/UIReview/eyedropper-selection.png`.

Context cursor: `EyedropperCursor` uses a dedicated readable 32×32 cursor texture with its hotspot at the pipette tip. It appears only while picking over the visible canvas and while the first EventSystem raycast hits the drawing surface. Leaving the canvas preserves picking mode. Preview, modal UI, panning, unavailable pointer, focus loss, component disable and scene teardown restore the default cursor. `BuildEyedropperCursor.Build` creates/wires the asset. `VerifyEyedropper.CursorCheck` passed enter/leave/reenter, blocking, UI occlusion, capture and disable cases; 73 EditMode tests passed. Hardware cursor appearance on other platforms has not been validated.
