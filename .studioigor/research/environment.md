# Environment research — 2026-12-05

## Selected setup

- Keep the exact project editor: Unity `6000.3.28f1`; do not upgrade or recreate the project.
- Use Unity CLI `1.3.0` as the supported command-line entry point for editor discovery, modules, authentication, licensing, Pipeline commands, tests and captures.
- Use the already-installed `com.unity.pipeline` `1.0.1` bridge in the running editor; it is local and reports ready on port 7800.
- Install the official Unity Codex plugin and configure the local Unity MCP bridge only with explicit user approval because the CLI reports that setup modifies agent configuration.
- Add Android Build Support, SDK/NDK and OpenJDK to the exact `6000.3.28f1` editor. Modules installed for `6000.3.27f1` cannot be reused safely.
- Keep Unity Test Framework `1.6.0`, visible meta files and text serialization. Use EditMode tests for the domain canvas and PlayMode/capture for the playable scene.

## Evidence from this machine

- Unity CLI: `1.3.0`, authenticated as Arsalan.
- Unity Personal license: active and assigned.
- Editor: `6000.3.28f1` installed; project editor is currently running and ready.
- Project: URP 17.3.0, Input System 1.20.1, Test Framework 1.6.0 and Pipeline 1.0.1 detected.
- Pipeline: editor reachable, safe mode off, no package update required.
- Windows build target is available. Android support is not yet attached to the exact editor revision.
- Git LFS `3.6.1` is available.

## Alternatives considered

- Unity Hub only: useful for human installs, but weaker for repeatable agent verification and capture.
- Deprecated third-party in-editor MCP packages: rejected in favor of Unity CLI + official Pipeline integration.
- Upgrade to a newer Unity editor: rejected because the brief forbids changing the project editor and the benefit does not justify migration risk.

## Primary sources

- Unity CLI documentation and repository: https://github.com/Unity-Technologies/unity-cli
- Unity Pipeline package documentation: https://docs.unity3d.com/Packages/com.unity.pipeline@1.0/manual/index.html
- Unity Android environment setup: https://docs.unity3d.com/Manual/android-sdksetup.html
- Unity Test Framework package: https://docs.unity3d.com/Packages/com.unity.test-framework@1.6/manual/index.html
- Unity asset serialization settings: https://docs.unity3d.com/Manual/class-EditorManager.html

## Verification plan

1. Attach Android modules to `6000.3.28f1` and re-run editor/module inventory.
2. Configure official Codex/Unity integration and prove a real editor command.
3. Create the minimal `Assets/Game` runtime assembly and BrushGym scene through the live editor.
4. Run EditMode tests, enter Play Mode and capture the Game view.
5. Record exact commands and results in `ENV.md`.
