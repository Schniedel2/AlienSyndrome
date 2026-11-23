# Agent Guide

## Project

- Void Relay is a local couch-coop top-down shooter written in C# with MonoGame `DesktopGL`.
- The current game has a scrolling co-op campaign and a fixed-screen deathmatch arena. `SPIELKONZEPT.md` contains decisions and proposals; proposals are not necessarily implemented.
- The project targets `net10.0` and references `MonoGame.Framework.DesktopGL` 3.8.5.1. Xbox is a future target, not a supported or tested build.

## Source map

- `Program.cs`: application entry point; writes unhandled exceptions to `crash.txt` beside the executable.
- `RelayGame.cs`: MonoGame host and state flow. Owns the lobby, input polling, pause/result overlays, update loop, and render dispatch.
- `Game/`: simulation and rules. `Session.cs` updates fighters, AI, waves, bosses, shots, pickups, damage, upgrades, and results. `Level.cs` owns maps, obstacle collision, visibility, and deathmatch rules. `Navigation.cs` provides cached grid pathfinding. `Combat.cs` defines actors, weapons, shots, and pickups. `Camera.cs` implements shared co-op framing and fixed arena framing. `Input.cs`, `Geometry.cs`, and `Effects.cs` hold input data, math, and effect state.
- `Presentation/`: rendering and audio. `WorldArt.cs` composes world draw passes; `BlockbenchRenderer.cs` loads and draws 3D models and volumetric shadows; `Canvas.cs` owns SpriteBatch helpers, sprite loading, and procedural textures; `InterfaceArt.cs` draws the lobby/HUD/overlays; `ArcadeAudio.cs` loads and plays WAV variants.
- `Content/`: runtime assets copied beside the executable. Models are in `Models/` (`.bbmodel`); sprites are in `Sprites/`; WAV files are in `Audio/`; shared material settings are in `Textures/Shared/materials.json`.
- `Content/Models/ASSET-STANDARD.md`: model axes, scale, rig, locator, and geometry conventions. Read it before changing or regenerating models.
- `tools/`: PowerShell asset tools for Blockbench rigs, WAV generation, sprite-atlas splitting, and alpha repair.
- `TODO.md`: central task list. `SPIELKONZEPT.md` records gameplay requirements and proposed modes. `README.md` documents player controls and startup.
- `bin/`, `obj/`, and `artifacts/` contain generated output; do not edit build output as source.

## Architecture and conventions

- Keep simulation rules in `Game/` and presentation in `Presentation/`. `RelayGame` connects them; avoid moving gameplay rules into renderers or UI classes.
- Gameplay and collisions use a flat `Vector2` plane. The 2.5D renderer maps that plane onto model X/Z; model Y is height. Current top-down levels have no jumping, bridges, or stacked walkable floors.
- The co-op camera keeps living players in one view and constrains team spread. Deathmatch stays fixed on one screen. Preserve this shared-screen behavior when changing modes or HUD dimensions.
- `Level` is the authority for movement, projectile, and line-of-sight collision. Obstacles have a 2D footprint and a `BlocksProjectiles` flag; keep visual and collision footprints aligned.
- Use named Blockbench bones and locators for mounts, muzzles, vents, and effects. Follow `ASSET-STANDARD.md`; do not replace model anchors with unexplained screen offsets.
- Game data is loaded at runtime from `AppContext.BaseDirectory/Content`; the project copies `Content/**` to build and publish output. There is no MGCB content build pipeline.
- Follow existing C# style: file-scoped `VoidRelay` namespace, nullable enabled, implicit usings, internal gameplay types, PascalCase members, and modern records/collection expressions where already used.
- Keep documentation aligned with implementation. In particular, the planned Jump'n'Run and Horde modes in `SPIELKONZEPT.md` are not implemented by the current `Mode` enum or gameplay loop.

## Build, run, and verification

- From this directory, build: `dotnet build AlienSyndrome.csproj -c Release`.
- Start with build: `game.cmd` (builds Release, then launches `bin/Release/net10.0/VoidRelay.exe`). Alternatively run: `dotnet run -c Release`.
- There is no automated test project in this directory. Use the affected gameplay path manually and follow the relevant verification items in `TODO.md`; use a Release build to catch compile errors.
- Close the running `VoidRelay.exe` before building if Windows reports that the output executable or assembly is locked.
- Assets must be present under the executable's copied `Content/` folder. When adding a runtime-loaded asset, update its loader/reference and ensure the file is included by the project.

## Work rules

- Use `TODO.md` as the central task list. When asked to complete all open TODOs, work through them independently in a sensible order and preserve the existing architecture.
- Verify affected behavior and, where possible, build after each completed task. Mark a TODO `[x]` only after implementation and verification; record blocked work or unresolved decisions in `TODO.md`.
- Avoid unrelated refactors. Update this guide when durable architecture or conventions change.
- Deathmatch currently supports up to eight total fighters, but only four local input devices; remaining slots are AI fighters. Do not imply eight physical controllers are supported.
