using UnityEngine;

namespace Blocks.Gameplay.Shooter
{
    /// <summary>Weapon-space contact points. Stock +Z points along the barrel; +Y is up.</summary>
    public sealed class WeaponGripAnchors : MonoBehaviour
    {
        public Transform stockContact;
        public Transform rightHandGrip;
        public Transform leftHandGrip;

        public bool IsValid => stockContact != null && rightHandGrip != null && leftHandGrip != null &&
            stockContact.IsChildOf(transform) && rightHandGrip.IsChildOf(transform) && leftHandGrip.IsChildOf(transform);

        /// <summary>Change heading without replacing the fitted up/roll with character-up.</summary>
        public static Quaternion FaceForwardPreservingRoll(Quaternion fittedRotation, Vector3 forward)
        {
            if (forward.sqrMagnitude < 0.000001f) return fittedRotation;
            forward.Normalize();
            var up = Vector3.ProjectOnPlane(fittedRotation * Vector3.up, forward);
            if (up.sqrMagnitude > 0.000001f) return Quaternion.LookRotation(forward, up);
            // At a vertical singularity there is no projected up vector. Use the
            // smallest swing from the fitted frame instead of choosing a new roll.
            return Quaternion.FromToRotation(fittedRotation * Vector3.forward, forward) * fittedRotation;
        }

        public void AlignStock()
        {
            var stockPosition = transform.InverseTransformPoint(stockContact.position);
            var stockRotation = Quaternion.Inverse(transform.rotation) * stockContact.rotation;
            transform.localRotation = Quaternion.Inverse(stockRotation);
            transform.localPosition = -(transform.localRotation * Vector3.Scale(stockPosition, transform.localScale));
        }
    }
}
