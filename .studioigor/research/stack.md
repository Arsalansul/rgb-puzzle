# Stack — research (2026-12-05)

Game: 2D gradual RGB painting/restoration, 1000×1000 canvas; Windows and Android first.

## Findings
- The existing project pins Unity `6000.3.28f1` (revision `8f082d2fe476`); Unity released it on 2026-11-03 with Windows and Android build support available.
- Newer 6000.6 builds exist, but changing editor versions would add migration risk and is explicitly outside the user's consent.
- The project already contains URP 17.3.0, Input System 1.20.1, Test Framework 1.6.0 and Pipeline 1.0.1; no new engine/package is needed for the brush gym.
- Unity's `Texture2D.SetPixelData` writes CPU-side texture data and requires `Apply` for upload. For this game the exact RGB model remains separate; the renderer batches dirty pixels/rectangles before `Apply` instead of uploading per pointer event.
- Android builds require Android Build Support plus Unity-managed SDK/NDK/JDK; installed modules must be verified in phase 4.
- 6000.3.28f1 has known Android/URP issues around background back navigation and device rotation; the brush gym should avoid relying on those paths and later test lifecycle/rotation explicitly.

## Options considered
- Unity 6000.3.28f1: chosen; existing project, C#, URP 2D, mature Windows/Android builds and the required Pipeline package already present. Cost: editor/license tooling and YAML assets require live-editor control.
- Godot 4: good lightweight 2D and agent-friendly text scenes, but would discard the existing Unity project and violate the brief.
- Defold: compact mobile runtime, but changes language/toolchain and offers no advantage large enough to justify migration.

## What this changes
- Keep Unity exactly at `6000.3.28f1`; do not upgrade during the prototype.
- Use one compact domain RGB array and one point-filtered `Texture2D`; batch dirty updates and call `Apply` at a controlled cadence.
- Treat Windows as the fastest playtest target and Android as the performance/input validation target.
- Verify Android module, Unity CLI, license, live Pipeline connection and capture route before scene work.

## Sources
- https://unity.com/releases/editor/whats-new/6000.3.28f1 (checked 2026-12-05)
- https://unity.com/releases/editor/archive (checked 2026-12-05)
- https://docs.unity3d.com/6000.0/ScriptReference/Texture2D.SetPixelData.html (checked 2026-12-05)
- https://docs.unity3d.com/6000.1/Documentation/Manual/android-sdksetup.html (checked 2026-12-05)
