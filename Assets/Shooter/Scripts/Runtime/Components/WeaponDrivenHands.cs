using Blocks.Gameplay.Core;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace Blocks.Gameplay.Shooter
{
    /// <summary>The chest holds the weapon; both arms follow it. Targets never depend on either arm.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class WeaponDrivenHands : MonoBehaviour
    {
        public AttachmentNode stockAnchor;
        public TwoBoneIKConstraint rightArm;
        public TwoBoneIKConstraint leftArm;
        public Transform rightTarget;
        public Transform leftTarget;
        [Tooltip("Character-specific wrist axes relative to the grip markers.")]
        public Vector3 rightWristRotationOffset;
        public Vector3 leftWristRotationOffset;
        public bool aimAtCrosshair = true;
        [Min(0.01f)] public float blendDuration = 0.15f;

        private WeaponController weapons;
        private AimController aim;
        private Animator animator;
        private bool mounted;
        private Quaternion fittedStockRotation;

        public bool ShouldMount(WeaponGripAnchors grips)
        {
            if (stockAnchor == null || rightArm == null || leftArm == null || rightTarget == null || leftTarget == null ||
                grips == null || !grips.IsValid || animator == null || weapons == null || weapons.CurrentWeapon == null) return false;
            return weapons.CurrentWeapon.GetCurrentState() != WeaponState.Reloading &&
                !animator.GetBool("IsReloading") && !animator.GetBool("IsSwitchingWeapon");
        }

        private void Awake()
        {
            weapons = GetComponent<WeaponController>();
            aim = GetComponent<AimController>();
            animator = GetComponentInChildren<Animator>(true);
            if (stockAnchor != null) fittedStockRotation = stockAnchor.transform.localRotation;
            SetWeight(0);
        }

        private void Update()
        {
            if (weapons == null) return;
            var weapon = weapons.CurrentWeapon as ModularWeapon;
            var grips = weapon != null ? weapon.GetComponent<WeaponGripAnchors>() : null;
            bool active = weapons.enabled && aim != null && aim.IsAiming && ShouldMount(grips);
            if (active != mounted || (active && weapon.transform.parent != stockAnchor.transform))
            {
                mounted = active;
                weapons.RefreshWeaponAttachment();
            }
            if (active)
            {
                if (aimAtCrosshair)
                {
                    var direction = aim.PreciseAimTargetPosition - stockAnchor.transform.position;
                    if (direction.sqrMagnitude > 0.01f)
                    {
                        var parent = stockAnchor.transform.parent;
                        var fittedFrame = parent != null ? parent.rotation * fittedStockRotation : fittedStockRotation;
                        stockAnchor.transform.rotation = WeaponGripAnchors.FaceForwardPreservingRoll(fittedFrame, direction);
                    }
                }
                UpdateGripTargets(grips);
            }
            float weight = Mathf.MoveTowards(rightArm != null ? rightArm.weight : 0, active ? 1 : 0,
                Time.deltaTime / Mathf.Max(0.01f, blendDuration));
            SetWeight(weight);
        }

        public void UpdateGripTargets(WeaponGripAnchors grips)
        {
            // Both proxies share the stock anchor's hierarchy, so chest animation moves
            // the gun and targets together during the rig graph's evaluation.
            rightTarget.SetPositionAndRotation(grips.rightHandGrip.position,
                grips.rightHandGrip.rotation * Quaternion.Euler(rightWristRotationOffset));
            leftTarget.SetPositionAndRotation(grips.leftHandGrip.position,
                grips.leftHandGrip.rotation * Quaternion.Euler(leftWristRotationOffset));
        }

        private void SetWeight(float value)
        {
            if (rightArm != null) rightArm.weight = value;
            if (leftArm != null) leftArm.weight = value;
        }

        private void OnDisable() { SetWeight(0); mounted = false; }
    }
}
