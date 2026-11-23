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
- `Alien_DorsalSpitter_01.bbmodel` is a raised, low-slung quadruped with separate head, carapace, legs, claws, tail, paired dorsal vents, and effect locators.
- `Alien_Drone_01.bbmodel` uses a compact broad shell and short tail. `Alien_Skitter_01.bbmodel` uses a narrow body, six longer legs, crown spines, and an extended tail; each regular enemy class loads its own rig.
- `Alien_Sentinel_01.bbmodel` has a single bright eye, a wide shell, four grounded legs, and paired front pincers. `Alien_Warden_01.bbmodel` has a heavier horned head, broad carapace, paired vents, and a long armored tail. The renderer scales the two bosses separately.
- Runtime rendering projects both dorsal vent anchors through their animated bone transforms and emits cycling smoke sprites with matching vent light pulses.
- Ground shadows project the animated mesh triangles of players, held weapons, aliens, and level cubes along the scene light direction into a soft screen-space silhouette.
- Eight `Weapon_*.bbmodel` files use the same grip origin, forward axis, hand mount, and muzzle location.
- `tools/New-BlockbenchRig.ps1` regenerates these Generic Model files. It creates the hierarchy and locator names above; the runtime loads free-form mesh faces and the named parent-bone hierarchy directly.
- The current C# renderer uses palette vertex colors, selected metallic highlights, two emissive accent palettes, and procedural walk, limb, head, and tail motion. Authored Blockbench keyframe sets, UV texture maps, and image-based metal reflections remain future art-pipeline work.
- `CameraTilt` is shared with `WeaponRig`. The orthographic camera shows a high view of the models and compensates ground depth so a model's foot position matches its 2D movement position.

## Geometry quality bar

- Use sculpted low-poly meshes with rounded or beveled three-dimensional forms, separate layered armor plates, and modeled seams. Give limbs, torso plates, shells, and weapons real thickness and overlapping volume.
- Use tapered limbs, joint gaps, asymmetric surface details, and layered chest and back armor. Avoid one-piece box torsos and block-shaped heads.
- Give each organic species a distinct head and body silhouette before adding surface color.
- Weapons should use separately named grip, receiver, barrel, emitter, and attachment rail meshes so addons and muzzle points can follow the correct piece.
- Keep pivots at real joints. Walking animations should move limbs around those pivots and keep feet near the ground plane.
