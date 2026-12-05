# Technology — rgb-pixel-canvas

ENGINE: unity
ENGINE VERSION: 6000.3.28f1
DIMENSION: 2D
LANGUAGE: C#
PLATFORMS: windows, android

## Decision
- context: existing Unity project; exact 1000×1000 RGB canvas; portable `Assets/Game`; mouse and touch; medium Android target.
- options: Unity 6000.3.28f1 — preserves project and ecosystem / editor-driven YAML; Godot 4 — strong 2D and text scenes / forbidden migration; Defold — small mobile build / new language and rewrite.
- choice and why: Unity 6000.3.28f1 because it is the user's existing selected stack, already has URP/Input System/Pipeline, and supports both first targets.
- consequences: no editor upgrade; scene/prefab/assets through live Unity; domain canvas independent from Unity UI/Input/network; external packages recorded separately. iOS, macOS, Linux and Web remain future candidates, not current setup targets.

## Budgets
- 60 fps target on a mid-range Android device and ordinary Windows PC; no per-pixel GameObjects or allocations while drawing.
- Domain canvas: 3,000,000 bytes for 8-bit-per-channel prototype data, plus controlled renderer/undo buffers; revisit precision only with playtest evidence.
- GPU canvas: one point-filtered `Texture2D` without mipmaps; upload dirty batches, never rebuild the scene for a pixel.
- Interactive input latency target: visible response within one rendered frame; repeated paint cadence configurable and independent of display resolution.
- UI: one main canvas view and lightweight edge panels; avoid full-screen post effects that blur the pixel grid.

## Project structure
- `Assets/Game/Game.asmdef` — runtime assembly and root portability boundary.
- `Assets/Game/Code/Runtime/Canvas` — exact RGB model and dirty-region data, no Unity UI/Input/network dependencies.
- `Assets/Game/Code/Runtime/Painting` — commands, brushes and local command processor interfaces.
- `Assets/Game/Code/Runtime/Input` — mouse/touch adapter into painting commands.
- `Assets/Game/Code/Runtime/UI` — presentation/controllers around the domain.
- `Assets/Game/Code/Editor` + `Game.Editor.asmdef` — scene/setup and editor-only utilities when needed.
- `Assets/Game/Code/Tests` + `Game.Tests.asmdef` — targeted domain tests only.
- `Assets/Game/Data`, `Materials`, `Prefabs`, `Scenes`, `Shaders`, `UI`, `Audio`, `Art` — created only when a real asset exists.
- Namespace root: `RGBPixelCanvas`; no global game classes.

## External Unity packages
- `com.unity.render-pipelines.universal` 17.3.0 — existing 2D rendering/post-processing dependency.
- `com.unity.inputsystem` 1.20.1 — existing mouse/touch adapter dependency; domain remains independent.
- `com.unity.test-framework` 1.6.0 — existing targeted EditMode tests.
- `com.unity.pipeline` 1.0.1 — existing Unity CLI/editor bridge; development-only integration.
