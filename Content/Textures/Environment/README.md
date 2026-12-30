# Void Relay Environment Props

These are original meshes and textures generated for Void Relay by
[`New-BlockbenchEnvironment.mjs`](../../../tools/New-BlockbenchEnvironment.mjs).
The script draws the texture pixels and builds the geometry locally. No third-party art is used.
The props and atlases follow the project’s asset licensing.

Each `Content/Models/Env_*.bbmodel` is an editable Blockbench Generic Model. The corresponding
512 × 512 atlas is embedded so the model can be moved by itself. The PNG beside this document is
the editable copy of that atlas. After painting an external PNG, replace the texture in Blockbench
and save with the texture embedded. The saved model supplies the atlas to the game.

| Asset suffix | Shape and materials | Animation or attachments |
| --- | --- | --- |
| Generator | Riveted shell, offset alternator, copper bands, twin coolant lines | `fx_exhaust`, `fx_glow`, `mount_service_module` |
| Console | Pedestal, raised keyboard, telemetry display, emergency switch | `mount_display`, `fx_control_active`, `fx_glow` |
| Fan | Rolled intake, recessed seven-blade rotor and separate motor hub | `rotor` group, `rotor_spin` editor loop, `fx_airflow`, `mount_service_hose` |
| Thruster | Open engine bell, ignition collar, ceramic cooling fins | `fx_exhaust`, `fx_glow`, `mount_ignition` |
| Wall | Layered bulkhead plates with a steel crown and strip lights | `mount_wall_service` |
| Airlock | Separate jambs and rails, track, split panels with lock indicators | `door_left`, `door_right`, `fx_door_sensor`, `mount_door_actuator` |
| Reactor | Pressure vessel, copper induction coils and cyan containment ring | `fx_steam`, `fx_glow`, `mount_reactor_cap` |
| Core | Violet energy cartridge with four independent supports | `fx_core_overload`, `fx_glow`, `mount_containment_lid` |
| Server | Paired rack computers with pull handles and status displays | `mount_network_port` |
| HeatExchanger | Copper fin stack, blue manifolds and paired return pipes | `fx_coolant_discharge`, `mount_monitor` |
| BaseWall | Three full bays with steel posts, inspection panels and cyan lights | `mount_wall_left`, `mount_wall_right`, `mount_wall_service` |
| FortifiedWall | Four full bays with thicker armour, hazard markings and amber lights | Same wall locators |
| LiftWall, LiftCover | Recessed guides, layered panels, status strips and steel crowns | `lift_panel` group and `lift_cycle` editor loop |
| BreakawayWall | Amber sacrificial plates, reinforcements and a hazard-striped crown | Fixed destructible panel in Lift Works |

The shared palette pairs painted blue steel with brushed metal, copper, graphite, ceramic,
and amber hazard markings. The atlases include original wear, recessed seams, bolts, inspection
plates, direction stencils, telemetry, cooling grilles and lit surfaces. Use the existing UVs
when editing an atlas. Each cell has edge padding for linear texture filtering.

Models use `Y` up and `-Z` forward, with the ground contact at `Y = 0`. The placement envelope
is `[-0.5, 0.5]` on X and Z and `[0, 1]` on Y for single props. The long wall variants have
three or four one-unit bays along X. Each bay has its own UV mapping. A level placement scales
and rotates the full wall to its collision footprint and height. The fan spins around local Y.
The airlock panels part along local X. The lift panels travel one model unit along local Y.
Their editor loop previews the motion. During play, the arena drives the shared lift position
for collision, panel geometry and shadows. `--barriers` limits the generator to these three props.
Keep the named groups and pivots when changing the model or animation. Mesh color slots 4 and 5
mark surfaces for the renderer’s emission effect.

Run `node tools/New-BlockbenchEnvironment.mjs --preview` from the repository root to render
the contact sheet to `artifacts/environment-asset-preview.png`. Models appear in the table
order. The preview uses its own camera and light for asset inspection. To regenerate all
assets, run `node tools/New-BlockbenchEnvironment.mjs --replace`. That explicit flag replaces
both model and PNG files, including manual edits to them.
Add `--walls` to work on only the two multi-bay walls. With `--preview` it writes
`artifacts/base-wall-preview.png`.
