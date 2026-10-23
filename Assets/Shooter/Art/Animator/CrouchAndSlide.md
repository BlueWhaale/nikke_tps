# Shooter crouch and slide Animator

The base layer includes Crouch Down, Crouch Unarmed, Crouch Armed,
Crouch Aim, Stand Up, and Running Slide. Existing upper-body weapon
states remain available over crouch locomotion, including firing and reload.

## Parameters for movement integration

The shooter input handler binds `Player/Crouch` to Left Ctrl only.
Hold Left Ctrl to crouch while grounded; release it to stand up.
ShooterAnimator writes `IsCrouching` from this input each frame.

- Set `IsCrouching` (bool) to enter crouch from standing locomotion.
  Press and release blend directly between standing and the appropriate
  crouch pose in 0.06 seconds, with no animation exit-time wait. These
  transitions can be interrupted to handle rapid press/release changes.
  Interruption Source is Next State so held input cannot restart the
  source transition while the blend is still running.
  Crouch Down and Stand Up clips remain available but are bypassed by Ctrl.
- To slide, set `IsCrouching` true and set the `Slide` trigger while grounded
  in standing locomotion. Movement code must enforce running eligibility.
- Keep updating `Speed` with horizontal movement speed. Running Slide blends
  into the appropriate crouch state when `Speed < 2`. Change the Speed
  condition on its three outgoing crouch transitions to tune this threshold.
- `WeaponTypeID == 0` selects unarmed crouch; any other value selects armed
  crouch. `IsAiming` selects the directional armed blend tree, driven by the
  existing `StrafeX` and `StrafeY` parameters.
- Unarmed and non-aiming armed crouch blend idle to forward walk over
  `Speed` 0–1. These use forward locomotion because the character turns to
  face movement when not aiming. Tune the walk threshold to match crouch speed.

Crouch idle and walking clips loop. Standing transitions and Running Slide
play once. Root translation and rotation are baked into the pose so movement
code controls displacement. Running Slide can hold its last pose if speed
has not fallen below the exit threshold. Falling interrupts these states.

Left Ctrl is connected to the Animator. Capsule height, overhead clearance,
crouch speed, and slide deceleration still need movement
integration. A dedicated slide-to-crouch clip was not supplied, so the slide
crossfades to crouch. Check this blend, weapon overlays, foot speed, and
retargeting in Unity before considering gameplay complete.
