# Environment — rgb-pixel-canvas

VERIFIED: yes

## Installed and confirmed

- Unity Editor `6000.3.28f1` at the existing project revision.
- Unity CLI `1.3.0`; authentication and Unity Personal license are active.
- Unity Pipeline `1.0.1` is present and the running editor is reachable.
- URP `17.3.0`, Input System `1.20.1`, Test Framework `1.6.0`.
- Git and Git LFS `3.6.1`.
- Windows desktop build support.

## Pending before verification

- Android Build Support + SDK/NDK + OpenJDK for editor `6000.3.28f1`.

## Integration and hello-project proof

- Official Unity plugin `unity@unity-agent-plugin` `0.1.10-beta` installed for Codex; it takes full effect next Codex session.
- Local Unity MCP configuration written and the live Pipeline connection successfully created a scene, recompiled scripts, entered Play Mode and captured Game View.
- Scene: `Assets/Game/Scenes/BrushGym.unity`.
- Compilation: 0 errors, 0 warnings.
- EditMode tests: 2 passed (`RgbCanvasModelTests`).
- Capture: `.studioigor/captures/brushgym-r2.png` (capture output stretches the docked Game View; runtime layout remains resolution-relative).
- Android module installation was attempted, but the Windows UAC prompt timed out before download; no Android module changes were made.

## Project rules

- All authored game files stay inside `Assets/Game`.
- Unity version and project identity remain unchanged.
- Scenes, prefabs and serialized Unity assets are created or changed through the live editor integration.
- Generated Unity folders remain ignored; source assets and `.meta` files are versioned.
