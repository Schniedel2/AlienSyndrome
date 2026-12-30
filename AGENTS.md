# Agent Guide

Before changing gameplay, menus, HUD, or controls, read and apply the [shared game development rules](../AGENTS.md) alongside this guide.

## Project

- Void Relay is a local couch-coop top-down shooter written in C# with MonoGame `DesktopGL`.
- The game has a scrolling co-op campaign, fixed-screen deathmatch arenas, and a separate fixed-screen Horde mode. `SPIELKONZEPT.md` records gameplay decisions and proposals.
- The project targets `net10.0` and references `MonoGame.Framework.DesktopGL` 3.8.5.1. Xbox is a future target, not a supported or tested build.

## Source map

- `Program.cs`: application entry point; writes unhandled exceptions to `crash.txt` beside the executable.
- `RelayGame.cs`: MonoGame host and state flow. Owns the lobby, input polling, pause/result overlays, update loop, render dispatch, and applies saved settings. `DisplayPreferences.cs` loads resolution, fullscreen, camera angle, music volume, language, and four local player-slot names from LocalAppData. `Game/GameText.cs` centralizes German/English UI translation; `Canvas` applies it to measured and rendered text.
- `Game/`: simulation and rules. `Session.cs` updates fighters, AI, waves, bosses, shots, pickups, damage, upgrades, and results. `Level.cs` owns maps, obstacle collision, visibility, and deathmatch rules. `Navigation.cs` provides cached grid pathfinding. `Combat.cs` defines actors, weapons, shots, and pickups. `Camera.cs` implements shared co-op framing and fixed arena framing. `Input.cs`, `Geometry.cs`, and `Effects.cs` hold input data, math, and effect state.
- `Game/ArenaLayout.cs` defines the Deathmatch maps and their authored vents, routed overhead pipes, reactor props, cycling airlocks and barriers. Reactor pulse settings are attached to `SolidCube` reactor props; `Level` derives runtime emitter positions from each prop footprint so moving a reactor also moves its pulse. A `Reactor` prop gets default pulse settings automatically; a `Core` can be opted in with explicit settings. Do not author detached reactor-position arrays. Keep cover, deck markings, spawn pads, pickups, control points, and hazard footprints aligned in the layout. `Level` owns airlock movement and collision; `Session` advances environmental cycles and applies hazard damage; `WorldArt` projects raised pipes, particles, lightning, warnings, and local light effects into the shared perspective view. Each map's first control point also supplies the Juggernaut start pickup.
- `Presentation/`: rendering and audio. `WorldArt.cs` composes world draw passes; `BlockbenchRenderer.cs` loads and draws 3D models and volumetric shadows; `Canvas.cs` owns SpriteBatch helpers, sprite loading, and procedural textures; `InterfaceArt.cs` draws the lobby/HUD/overlays; `ArcadeAudio.cs` loads and plays WAV variants with screen-center distance attenuation and horizontal stereo panning for world-positioned cues. Sounds without a world position stay centered.
- `Content/`: runtime assets copied beside the executable. Models are in `Models/` (`.bbmodel`); sprites are in `Sprites/`; WAV files are in `Audio/`; shared material settings are in `Textures/Shared/materials.json`; the Rajdhani Medium UI font and its SIL-OFL license are in `Fonts/` and are loaded by `Canvas` through FontStashSharp.
- `Content/Sprites/UI/TitleScreen.png` is the menu background; `InterfaceArt` overlays the title and interactive menu items.
- `Content/Models/ASSET-STANDARD.md`: model axes, scale, rig, locator, and geometry conventions. Read it before changing or regenerating models.
- `tools/New-BlockbenchAlienRoster.mjs` generates the five original alien models with embedded atlases. `Alien_Oculith_01.bbmodel` is small melee chaff; Riftweaver and Nebelrochen are scaled Leviathan bosses. `BlockbenchRenderer` maps all three models, applies their uniform scales, and animates tentacles, legs, wings, and fins with `BoneMotion`. The alien renderer uses outward winding, individual leg pivots, and separate light colors for Sentinel and Prism and for Warden and Titan. Read `Content/Models/ASSET-STANDARD.md` for the species generator and rig details.
- `tools/`: PowerShell asset tools for the original Blockbench rigs, WAV generation, sprite-atlas splitting, and alpha repair. `New-BlockbenchInteractiveProps.py` regenerates barrels and the grenade pistol; `New-GrenadeWeaponSprites.py` regenerates grenade assets; `New-LaserMinigunIcon.ps1` regenerates the transparent six-barrel pickup icon.
- `TODO.md`: central task list. `SPIELKONZEPT.md` records gameplay requirements and proposed modes. `README.md` documents player controls and startup.
- `bin/`, `obj/`, and `artifacts/` contain generated output; do not edit build output as source.

## Architecture and conventions

- Keep simulation rules in `Game/` and presentation in `Presentation/`. `RelayGame` connects them; avoid moving gameplay rules into renderers or UI classes.
- Gameplay and collisions use a flat `Vector2` plane. The 2.5D renderer maps that plane onto model X/Z; model Y is height. Current top-down levels have no jumping, bridges, or stacked walkable floors.
- The campaign camera keeps living players in one view and constrains team spread. Deathmatch and Horde frame their complete arenas on one screen. Preserve this shared-screen behavior when changing modes or HUD dimensions.
- On Windows, `app.manifest` declares per-monitor DPI awareness. DesktopGL borderless fullscreen uses the actual SDL drawable pixel size for presentation and mouse mapping. Keep that size separate from the saved resolution used when returning to windowed mode.
- Deathmatch team modes use an explicit pre-match player-slot assignment. The visible team names are their colors (currently BLAU and ROT); team 1/2 remain internal indices. The four-color palette is blue, red, green, yellow. Team 1 spawns and respawns on the left. Team 2 starts and respawns on the right at the matching points rotated 180 degrees around the arena center. Keep team colors distinct from the per-slot marker colors.
- `MatchStart` carries the validated setup into `Session`, including the resolved arena and a copy of the team assignments. Restarts reuse the active setup. Human slot numbers stay stable during play. `RelayGame` maps slots to devices and consumes A from a spare pad when it takes over a disconnected slot.
- `Level` is the authority for movement, projectile, and line-of-sight collision. Obstacles have a 2D footprint and a `BlocksProjectiles` flag; keep visual and collision footprints aligned.
- `HordeLayout` defines the Quarantine Deck, shared supply positions and its four arrival zones. `Session.Horde` owns the endless wave queue, bot behavior, intermissions and per-slot supply pickups. `Level.FightsAliens` shares projectile targeting and revival rules with the campaign while Horde uses its own flow and results.
- Switch Raid uses its own lobby assignment for two Blue defenders and four or six Red raiders. `ArenaLayout.RaidSwitch` supplies the authored switch positions and defines which arenas `ArenaRules` offers in that mode. `Session` uses this same position for scoring and bots, and Blue's pickups equip the existing Laser Minigun as a normal weapon.
- `ReactorCycle` tracks charging, armed and discharge visuals for each emitter. `Session` resolves one discharge per cycle and supplies the same state to `WorldArt`.
- `ArenaBarrier` supplies the lift height and destruction state for collision and rendering. `BlockbenchRenderer` translates the `lift_panel` group and clips it at deck height in both geometry passes.
- `MissionScore` loops and crossfades the Exploration, Combat, and Boss WAVs under `Content/Music`. Campaigns pick a set through `CoopCampaigns` and Horde uses the Dunkelzone set. Both use `Session.GameplayScoreCue`. `MenuScore` plays the title loop; `RandomCombatScore` loops an existing Combat/Boss WAV selected at each Deathmatch start. The saved music volume applies throughout.
- `CoopCampaigns` lists starting rooms and defines the co-op order. Keep saved indices stable and append new entries. `RelayGame` advances after a timed victory screen and keeps the selected lobby entry separate from the active run. Hubwerk, Dunkelzone, and Doppelkern each have a layout and a partial `Session` file. Doppelkern tracks two bosses through `Aliens`; the legacy `Boss` property still serves the single-boss missions. Its timed armory uses the same sliding-door collision as other missions.
- `LeviathanLayout` defines the three boss decks and their spawns. `Session.Leviathan` owns the squad thresholds, gates, resupply, and wave progression. The Colossus shares Bastion’s mesh and anchor rig. Its armor and strike damage come from simulation state, and its shot-angle function also supplies the ground warnings.
- `Level.WindDirection` gives the shared airflow. `Session` emits and updates vent particles, and toxic exposure uses the dense part of those same particles. Vent cycle settings belong to a placed `Fan` `SolidCube`; `Level` derives each emitter position from that model placement. Do not add independent vent position arrays.
- Use named Blockbench bones and locators for mounts, muzzles, vents, and effects. Follow `ASSET-STANDARD.md`; do not replace model anchors with unexplained screen offsets.
- Station props use normalized Blockbench meshes with embedded PNG atlases. Their placement and collision dimensions come from `Level`. Campaign placements set `PreserveModelRatio` and use model-sized tile footprints; do not stretch these props to arbitrary obstacle rectangles. Deathmatch placements may use explicit fitted dimensions where the arena layout needs them. Animate the visible airlock panels and their collision opening from the same gate progress, and reuse each animated model pose in the shadow pass.
- Game data is loaded at runtime from `AppContext.BaseDirectory/Content`; the project copies `Content/**` to build and publish output. There is no MGCB content build pipeline.
- Follow existing C# style: file-scoped `VoidRelay` namespace, nullable enabled, implicit usings, internal gameplay types, PascalCase members, and modern records/collection expressions where already used.
- Keep player-facing weapon and shield descriptions with their gameplay definitions in `Game/Combat.cs`. The start-menu guide enumerates those catalogs; any new item or gameplay change must update the adjacent description so the guide stays current.
- Keep the front menu as explicit items for language, co-op, deathmatch, Horde, settings, guide, and exit. The language switch remains the first item and uses the flag atlas in `Content/Sprites/UI/LanguageFlags.png`; `RelayGame` owns selection/input and persists the setting, while `InterfaceArt` draws the selected state.
- Route player-facing UI text through `Canvas.Text`/`TextWidth` so both languages stay measured and rendered consistently. Add vocabulary and full-phrase entries to `Game/GameText.cs` when introducing UI/gameplay terms; keep German as the default and persist the selected `GameLanguage` through `DisplayPreferences`.
- Keep documentation aligned with implementation. The Jump'n'Run concept in `SPIELKONZEPT.md` is a proposal.

## Build, run, and verification

- From this directory, build: `dotnet build AlienSyndrome.csproj -c Release`.
- Start with build: `game.cmd` (builds Release, then launches `bin/Release/net10.0/VoidRelay.exe`). Alternatively run: `dotnet run -c Release`.
- Run GPU-independent regression tests with `dotnet test Tests/VoidRelay.Tests.csproj -c Release`. Use `TODO.md` for checks that still need the renderer, an audio device, or physical controllers.
- `.github/workflows/windows-ci.yml` builds the Windows Release and runs those tests on pushes to `main`, pull requests to `main`, and manual runs. It verifies the executable and the copied tracked `Content` files, then stores the TRX report for seven days.
- Close the running `VoidRelay.exe` before building if Windows reports that the output executable or assembly is locked.
- Assets must be present under the executable's copied `Content/` folder. When adding a runtime-loaded asset, update its loader/reference and ensure the file is included by the project.

## Work rules

- Use `TODO.md` as the central task list. When asked to complete all open TODOs, work through them independently in a sensible order and preserve the existing architecture.
- Verify affected behavior and, where possible, build after each completed task. Mark a TODO `[x]` only after implementation and verification; record blocked work or unresolved decisions in `TODO.md`.
- Avoid unrelated refactors. Update this guide when durable architecture or conventions change.
- Deathmatch currently supports up to eight total fighters, but only four local input devices; remaining slots are AI fighters. Do not imply eight physical controllers are supported.

## Agent-assisted workflow

- `TODO.md` is the authoritative task queue. Keep infrastructure tasks separate from gameplay tasks, and do not change game behavior while implementing test/debug tooling unless explicitly requested.
- Before implementation, define a bounded task, touched areas, and acceptance checks. Parallelize only independent work; integrate and review all changes in the main checkout.
- Preserve existing modes and controls. Add regression coverage before changing simulation behavior; keep deterministic seams (for example seeded randomness) optional so normal play remains unchanged.
- Follow [AGENT-WORKFLOW-PLAN.md](AGENT-WORKFLOW-PLAN.md) for the proposed automated test and local debug interfaces. Update it when the architecture or chosen tools change.
- For each completed task, run the relevant automated checks and a Release build when possible. Mark TODO items complete only after the stated checks pass; document limitations and unverified manual checks.
