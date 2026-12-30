# Void Relay 2.5D model standard

This file defines the shared Blockbench conventions before detailed production models are made. It is the source of truth for the marine, aliens, held weapons, armor addons, particle attachments, and level props.

## View and scale

- Model files use Blockbench's Generic Model format so the organic and machined parts can use polygon meshes, groups, and animation bones instead of Minecraft-style box figures.
- The game camera looks down at a high, fixed angle onto the XZ movement plane. World height is Y. Positive screen-up is model forward, along negative Z. The projection keeps ground positions aligned with the 2D gameplay plane while allowing model height to read on screen.
- Keep all Blockbench models in one shared scale. The renderer applies a uniform `1.55` scale to the marine and weapons; shadows and muzzle offsets derive from the shared `WeaponRig.ModelScale`.
- Put the model origin on the ground at the character's movement and collision center. Standing marine height runs along positive Y; forward is negative Z. The alien can use a lower, multi-legged stance while keeping its full body volume above the floor.
- Put ground-contact geometry at Y=0. Build visible thickness upward in positive Y.
- Build full three-dimensional volumes with visible height, rounded transitions, modeled undersides, and details that read from above and at the camera's fixed angle. Do not flatten models to imitate top-down sprites or orient a standing character face-up toward the camera.
- Model faces and narrow details should remain readable in the smallest in-game view at the team's maximum zoom-out.
- Set `"shading": "smooth"` on curved mesh parts when soft lighting transitions suit the shape. The importer averages normals by vertex ID within each element, including across UV seams that share those IDs. Separate IDs or elements at hard edges. Flat meshes and meshes without a setting retain face shading. Smooth shading affects lighting and leaves the silhouette unchanged.
- Use UV-mapped metal and painted surfaces for the model, with separate emissive materials for visor, weapon indicators, alien vents, and warning tissue. Do not make every surface reflective. The prototype renderer provides sharp specular highlights on selected metal palettes and a restrained emissive response on cyan and violet detail palettes; image-based reflections can be added with a material/texture pipeline later.

## Rig and attachment names

Export these names consistently so code and future effects can find attachment points without hard-coded mesh offsets.

Marine bone groups

- `root`, `torso`, `helmet`, `arm_left`, `arm_right`, `leg_left`, `leg_right`, `pack`

Marine attachment locators

- `mount_weapon_primary` on the forward right hand.
- `mount_weapon_secondary` on the left hand or offhand bracket.
- `muzzle_weapon` at the end of the equipped weapon barrel.
- `mount_backpack` centered on the back.
- `mount_shoulder_left` and `mount_shoulder_right` for armor, lights, or addons.
- `mount_utility_belt` for carried equipment.
- `fx_foot_left` and `fx_foot_right` for foot dust or footsteps.

Alien attachment locators

- `root`, `carapace`, `head`, and independently animated limb groups.
- `mount_carapace_top`, `mount_carapace_left`, and `mount_carapace_right` for armor, growths, or addons.
- `fx_vent_dorsal_left` and `fx_vent_dorsal_right` at paired dorsal openings. Smoke, steam, spores, or bioluminescent particles originate here.
- `fx_mouth` for spit, breath, or bite effects.
- `fx_attack_primary` for directed projectiles.
- `mount_tail_tip` for tail equipment or attack attachments when the alien has a tail.
- `hit_center` for visible hit sparks and hit-reaction focus.

Store locator origins in the model's bind-pose coordinates and place each locator group under its named parent bone. The renderer applies the parent's pivot transform so a locator follows its bone. Their forward axis points in the emitted effect or attached equipment's forward direction.

## Current prototype assets

- `Marine_01.bbmodel` is an upright marine assembled from separate rounded mesh pieces for the undersuit, armor, helmet, limbs, backpack, and visible equipment mounts.
- `Alien_DorsalSpitter_01.bbmodel` has a wide mouth and two raised dorsal reservoirs. `Alien_Drone_01.bbmodel` has a compact green shell, low hooked jaws and a short stinger. `Alien_Skitter_01.bbmodel` has six individually pivoted legs, an elongated silhouette and amber markings.
- `Alien_Sentinel_01.bbmodel` has a single bright eye and two curved front pincers. `Alien_Warden_01.bbmodel` has a wedge-shaped head with horns, layered shoulder plates and a long armored tail. Prism shares Sentinel's mesh and Titan shares Warden's mesh. The paired bosses use different scales and retint the neutral light regions of their atlases at runtime.
- The five models use outward-wound sweeps with smooth normals on curved surfaces and one embedded 512×256 PNG atlas per model. The six or four leg pivots are at the hips and the paired dorsal anchors follow the carapace. Use `node tools/New-BlockbenchAlienRoster.mjs --replace` with Node 22.2 or newer to intentionally regenerate these models. The generator only writes these five alien files.
- `Alien_Bastion_01.bbmodel` is an original Void Relay design for Doppelkern. Its 126 closed meshes and embedded 512×256 PNG atlas are generated from scratch by `tools/New-BlockbenchBastion.mjs` and `tools/BastionLegs.mjs`. Run `node tools/New-BlockbenchBastion.mjs` with Node 22.2 or newer. Only add `--replace` to intentionally overwrite a saved model. No external assets are needed.
- Bastion uses outward-facing triangles and quads with clockwise culling in MonoGame. Keep the six `leg_{front,middle,rear}_{left,right}` hips, paired `limb_*` claws and `mantle_*` shell pivots. Parent each dorsal vent to the corresponding mantle. `BlockbenchRenderer.BastionMotion` drives walking, shell opening and recoil in the game and shadow passes. Blockbench shows the bind pose. The gameplay radius remains 58 at scale 3.2, with decorative sickle tips extending beyond it.
- `Alien_Oculith_01.bbmodel` is a compact one-eyed creature with eight independently pivoted tentacles. `tools/New-BlockbenchOculith.mjs` generates its mesh, atlas, and paired dorsal vent locators. The runtime uses scale 0.62, collision radius 15, and fast melee chaff tuning; its tentacles sway independently through `BlockbenchRenderer.BoneMotion`.
- `Alien_Riftweber_01.bbmodel` is an original boss design based on the stance and eye arrangement of a jumping spider. The 512×256 embedded atlas and all 113 meshes were produced locally from `tools/New-BlockbenchRiftweber.mjs` and `tools/RiftweaverLegs.mjs`. Run the former with Node 22.2 or newer. Use `--replace` for an intentional overwrite. The bind pose places all eight foot anchors on Y=0, with knees under hips and feet under the corresponding knees. The jaws and paired silk emitters have their own pivots. The model has 8,560 triangles. In play it is a Leviathan boss at uniform scale 1.7, with animated legs, telegraphed ring/fan projectile patterns, and health/speed scaling per local player.
- `Alien_Nebelrochen_01.bbmodel` is an original hovering ray boss design with 55 meshes, 7,132 triangles and an embedded 512×256 atlas. The body floats above its ground pivot in the bind pose. Each wing has a closed membrane around its own pivot and a wingtip locator. The forked tail has separate fin pivots and tip locators. Run `node tools/New-BlockbenchNebelrochen.mjs` with Node 22.2 or newer. Its fin profiles live in `tools/NebelrochenFins.mjs`. Riftweber and Nebelrochen share the Blockbench exporter in `tools/BlockbenchCreature.mjs`. Both designs and textures were created for Void Relay. In play it is a Leviathan boss at uniform scale 1.7, with animated wings/fins, a longer-range radial/fan pattern, and health/speed scaling per local player.
- Runtime rendering projects both dorsal vent anchors through their animated bone transforms and emits cycling smoke sprites with matching vent light pulses.
- Ground shadows project the animated mesh triangles of players, held weapons, aliens, and level cubes along the scene light direction into a soft screen-space silhouette.
- Nine `Weapon_*.bbmodel` files use the same grip origin, forward axis, hand mount, and muzzle location.
- `Weapon_GrenadePistol_01.bbmodel` follows the same hand and muzzle anchors. Its shot uses a separate gameplay altitude, so it can clear tall cover before its timed fuse detonates.
- `Barrel_Explosive_01.bbmodel`, `Barrel_Acid_01.bbmodel`, and `Barrel_Gas_01.bbmodel` are actual 32-sided free-form cylinders, each 32 model units high before the runtime's 1.42 scale. Shell, paint panels, hoops, lid, and service ports are separate editable UV-mapped elements. Keep the bottom at Y=0 when changing their height.
- `tools/New-BlockbenchRig.ps1` regenerates the marine and original eight weapon rigs. It creates the hierarchy and locator names above. The runtime loads free-form mesh faces and named parent bones.
- `tools/New-BlockbenchInteractiveProps.py` regenerates the three hazard barrels and grenade pistol without touching the other rigs. The runtime renders their mesh elements and casts their mesh silhouettes into the volumetric ground-shadow pass. Their current in-game color comes from palette slots; the Blockbench UV maps are ready for a future painted-texture pipeline.
- Marines, weapons and barrels still use palette vertex colors. The `Env_*.bbmodel` station props use a single embedded PNG atlas per model and pixel UVs per face corner. Original editable copies live in `Content/Textures/Environment`. After editing an atlas, replace it in Blockbench and save with the texture embedded. Mesh color slots 0–2 mark metallic surfaces and 4–5 mark emissive surfaces. `fx_glow` can place a small glow at the visible emitter.
- Alien palette materials are selected by palette slot in `BlockbenchRenderer` and tuned in `Content/Textures/Shared/materials.json`: slot 1 is the metallic carapace, slot 2 is semi-metallic chitin, and the remaining non-emissive slots stay organic and rough. Keep eye/vent slots 4–5 emissive. The runtime uses MonoGame `BasicEffect` specular highlights, so this is a restrained material response rather than full PBR or image-based reflections.
- Environment models use one-unit bays. Single props cover about -0.5 to +0.5 in X and Z. `Env_BaseWall` and `Env_FortifiedWall` span three and four bays along X, with a separate UV layout on each bay. Y runs from the ground at 0 to a maximum of 1. Campaign placements scale all model axes together and derive collision footprints from those model dimensions; do not stretch a campaign prop to an unrelated cuboid. Arena placements can explicitly fit a model to a designed footprint. Long wall placements rotate 90 degrees when needed. Rendered props and shadow silhouettes use the same transform.
- The fan mesh animates around the local Y axis at its `rotor` group pivot. Airlock panels belong to `door_left` and `door_right`. Their exposed geometry extends from local X ±0.35 to the center when closed. The C# runtime drives panel travel and collision from the same sector gate progress.
- `CameraTilt` is shared with `WeaponRig`. The perspective camera shows a high view of the models and compensates ground depth so model foot positions remain aligned with the 2D movement plane. 2D world art uses the same view and projection as the 3D meshes; keep their shared camera matrices in sync.

## Geometry quality bar

- Use sculpted low-poly meshes with rounded or beveled three-dimensional forms, separate layered armor plates, and modeled seams. Give limbs, torso plates, shells, and weapons real thickness and overlapping volume.
- Use tapered limbs, joint gaps, asymmetric surface details, and layered chest and back armor. Avoid one-piece box torsos and block-shaped heads.
- Give each organic species a distinct head and body silhouette before adding surface color.
- Weapons should use separately named grip, receiver, barrel, emitter, and attachment rail meshes so addons and muzzle points can follow the correct piece.
- Keep pivots at real joints. Walking animations should move limbs around those pivots and keep feet near the ground plane.

## Lessons from the Bastion generator

- For complex original creatures, keep the model definition, reusable geometry functions, and output asset as separate, editable stages. Build the face-generation and ring-winding convention into a helper so mesh names, UV assignment, normals, and caps stay consistent across limbs and shells. Use a transported ring frame so the section does not unexpectedly twist along an articulated shape. Avoid zero-radius ends. Use a small positive tip radius and a real cap to prevent degenerate triangles.
- Give each moving member one named pivot group. Parent its mesh and any associated locator to that group. Build a clear neutral pose first, then animate walking, telegraph and recoil around the actual group pivot in both render and shadow passes.
- Keep color and material intent in explicitly addressed atlas slots. Put organic base materials, metallic plates, accent tissue, emissive vents and bright cores in separate zones and document them. Keep UV coordinates bounded within each island.
- Validate the editable .bbmodel, embedded image, mesh bounds, winding, per-face normal, closed sweep, UV, pivots, and anchors before runtime integration. Import and render a separate copy through the production loader. Inspect the complete pose and telegraph in gameplay, plus close-ups at intended scale and camera angles from 45° to 90°. This project exposed outward-wound shells hidden by the actor renderer's previous cull mode, an overlapping radial warning ring, and horns crossing a pivoting plate during recoil. Use runtime culling, effect overlays and posed geometry in visual review.
