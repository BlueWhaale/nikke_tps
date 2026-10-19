# Playable characters and weapons

Keep movement, camera, input, and combat in the shared Shooter player. Give each
character a player prefab and a `PlayableCharacter` asset. Give each weapon its
own prefab and `WeaponData`, and group weapons in `WeaponLoadout` assets.

## Rapi example

Run **Nikke > Create Rapi Example** in Unity. This creates
`Characters/Rapi/Player_Rapi.prefab`, `Loadout_Rapi.asset`, and
`Character_Rapi.asset`. The builder uses the existing Shooter player, retargets
its humanoid bone references and named weapon sockets to `Models/rapi.fbx`, and
keeps Rapi's imported Animator hierarchy and materials. Socket offsets and scale
are converted between the sample skeleton's units and Rapi's FBX units. The
example uses visual elimination rather
than the sample character's ragdoll; create a Rapi-specific ragdoll separately.

`Weapons/Rapi/Weapon_Rapi.prefab` uses `rapi_gun.fbx` with the assault rifle's
automatic firing and hitscan components. `WeaponData_Rapi.asset` copies the
assault rifle's stats, effects, animation type, and socket names so future
balancing changes can be made independently. Rapi's loadout starts with her gun
and also includes the sample weapons so weapon switching can be exercised.

Assign `Player_Rapi.prefab` to the GameManager's **Player Prefab** in a copy of
the Shooter test scene. Remove any existing scene player, since GameManager
reuses an existing player before spawning its configured prefab. For a future
selection menu, keep a list of `PlayableCharacter` assets and spawn the selected
entry with `Spawn(position, rotation)`; use one player spawn owner per scene.

## Weapon fitting scene

Rapi now uses **stock-led aiming with IK for both hands** on her rifle and the
sample assault rifle. Other weapons retain their existing hand attachment.

1. Open the fitting scene and **Nikke > Weapon Fitting > Open Tool**.
2. Select Rapi and a rifle, keep **Stock + two-hand IK** enabled, and click
   **Show selected weapon**.
3. Move `ShoulderStockAnchor` to the shoulder contact point. Its +Z axis is the
   gun's forward direction; **Face weapon forward** aligns it to the character
   while preserving the fitted roll instead of forcing character-up.
4. **Select gunstock contact** and place `StockContact` on the butt of the gun.
   Orient its blue (+Z) axis down the barrel and green (+Y) axis towards the top.
5. Position/rotate **RightHandGrip** at the handle and **LeftHandGrip** under the
   fore-end. These are starting markers and should be fitted to the mesh.
6. Click **Preview both hands IK** after moving the stock or either grip.
   The tool warns if a hand target is outside reach. Bone lengths are preserved.
7. **Save stock position to character prefab** persists the shoulder placement.
   Select each edited contact/grip and use **Save selected weapon transform to
   weapon prefab** to persist its position and rotation.

While aiming, the weapon attaches to the chest's stock anchor, independently of
either hand. Fixed IK proxy targets copy the weapon's grip positions and wrist
rotations, so weapon switching does not require rebuilding the rig. The stock
anchor is a RigTransform so its adjustable orientation is synchronized into the
animation stream. IK fades out during reload/switching, returning the gun to its
ordinary hand socket, and the back socket is used when not aiming.

`WeaponDrivenHands.aimAtCrosshair` points the stock anchor at the crosshair during
gameplay while preserving its authored up/roll relative to the chest. Disable it
in the character prefab to keep the authored stock rotation.
Wrist rotation offsets on that component compensate for each character's bone
axes. No IK target is parented to an arm, preventing a gun/hand dependency cycle.

**Nikke > Weapon Fitting > Configure Stock and Both Hands** installs/reconnects
the setup while preserving existing contact/grip marker positions. **Refresh
Stock Preview** updates the saved fitting scene using this setup.

Open `TestScenes/WeaponFitting.unity`, then **Nikke > Weapon Fitting > Open Tool**.
The hand/back socket workflow below applies when **Stock + two-hand IK** is
disabled, or when the selected character/weapon has no stock setup.
This is an Edit mode fitting scene: Rapi and the sample player stand side by side
on a one-metre grid, with gameplay and animation updates disabled.
Rapi previews her gun; the sample character previews the original assault rifle.
Preview containers ignore the prefab's authoring position, matching gameplay's
attachment of the weapon child at the socket origin.

1. Drag either scene character into **Character instance** and choose a weapon prefab.
2. Select **Hand** or **Back / idle**, then **Show selected weapon**.
3. Use **Select socket** and Unity's Move (W) / Rotate (E) tools, or edit the local
   position/rotation fields. Preserve socket scale: it compensates for FBX units.
4. Use **Save socket to character prefab** to persist only the socket transform.
   This affects all weapons using that socket on this character.
5. Use **Select weapon model** or **Select muzzle** to adjust shared weapon geometry
   or firing origin, then **Save selected weapon transform to weapon prefab**.
6. Select an animation clip and time and use **Preview pose**, then **Freeze preview
   pose for fitting**. The frozen pose is a scene-only adjustment; Undo restores it.
   You can edit/save socket transforms in this pose without saving bone poses.
7. For difficult grips, use **Create / select right-hand grip marker** and move
   the marker to the centre of the gun's handle. **Snap grip to right hand** places
   that point at the hand bone (or a custom **Hand / palm target**). **Point muzzle
   forward** and the roll buttons rotate the gun around that grip, preventing
   rotation from moving it out of the hand. Save the character socket afterwards.
   Check the result in the normal Shooter scene with aiming and rigging enabled.

Saving transforms does not apply the fitting scene's disabled gameplay components
to the player/weapon prefabs. The fitting scene is for placement, not firing tests.
**Nikke > Weapon Fitting > Create Scene** regenerates the scene if needed.

## Adding another character

1. Import the model as **Humanoid** and validate its Avatar mapping.
2. Create a player prefab from the shared Shooter player. Replace its visual
   skeleton, preserve the animation controller, and reconnect rig constraints,
   animation references, and weapon sockets to the new humanoid bones. The Rapi
   builder is a concrete reference for these steps.
3. Keep unique materials and create character-specific colliders/ragdolls.
4. Create a loadout and a **Nikke > Playable Character** asset referencing the
   player prefab and loadout.

## Adding another weapon

1. Duplicate the closest weapon archetype (assault rifle, shotgun, handgun, etc.).
2. Replace the visual model, retain the gameplay components, and give it a unique
   prefab name.
3. Duplicate its WeaponData, assign that copy to ModularWeapon, and tune stats.
4. Position Muzzle and ShellEjection on the new model; verify forward direction,
   hand/idle attachment offsets, scale, and obstruction checks in Play mode.
5. Add the prefab to a WeaponLoadout. Existing next/previous weapon inputs cycle
   the list; the default index selects the starting weapon.

The Rapi builder updates its generated assets when rerun. Save manual tuning in
a separate prefab before rebuilding. Verify idle, walk/run, jump, aim, firing,
reload, switching, elimination, and respawn in the Editor after generation.

## Character toon shading

Rapi's 36 shared character materials use `Nikke/URP/Character Toon`, defined in
`Assets/Toon/Shader/NikkeCharacterToon.shader`. This is a separate URP shader;
the bundled legacy UTS2 shaders require the Built-in pipeline and are unchanged.
The shared materials are already referenced by the FBX importer and player prefab,
so existing instances and newly generated Rapi examples pick up the toon shading.
Base textures, tints, culling, and the existing premultiplied transparent material
are preserved. Select a material to adjust First/Second Shade Tint, Light / Shade
Step, Deep Shade Step, and Shade Feather. This shader provides two shade bands,
main-light shadows, ambient lighting, additional lights, fog, and URP shadow/depth
passes; it does not reproduce the full UTS2 feature set or its outlines.

Run **Nikke > Validate Character Toon Materials** in the Unity editor to check
material texture references and compile the shader passes.
