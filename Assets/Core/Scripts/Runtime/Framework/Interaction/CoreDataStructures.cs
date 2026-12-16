using System;
using UnityEngine;

namespace Blocks.Gameplay.Core
{
    /// <summary>
    /// A struct that encapsulates all the necessary information about a single "hit" event.
    /// This is used to pass data from a source of damage (like a projectile or weapon) to a target
    /// </summary>
    [Serializable]
    public struct HitInfo
    {
        #region Fields

        /// <summary>
        /// The base amount of damage or effect magnitude.
        /// </summary>
        public float amount;

        /// <summary>
        /// The world-space coordinate where the hit occurred.
        /// </summary>
        public Vector3 hitPoint;

        /// <summary>
        /// The surface normal at the point of impact.
        /// </summary>
        public Vector3 hitNormal;

        /// <summary>The collider struck, when the hit originated from a physics query.</summary>
        public Collider hitCollider;

        public ulong attackerId;

        /// <summary>
        /// The physical force to be applied at the hit point, used for knockback or physics reactions.
        /// </summary>
        public Vector3 impactForce;

        #endregion
    }

    /// <summary>
    /// A struct representing the current state of a single gameplay stat (e.g., Health, Stamina) at runtime.
    /// <see cref="IEquatable{T}"/> for efficient comparisons.
    /// </summary>
    public struct RuntimeStat : IEquatable<RuntimeStat>
    {
        #region Fields

        /// <summary>
        /// A unique integer hash representing the stat's name (e.g., from Animator.StringToHash("Health")).
        /// </summary>
        public int StatHash;

        /// <summary>
        /// The current floating-point value of the stat.
        /// </summary>
        public float CurrentValue;

        /// <summary>
        /// The unique identifier of the player who caused this stat modification.
        /// Used to track the source of damage, healing, or other stat changes for attribution purposes.
        /// </summary>
        public ulong SourcePlayerId;

        /// <summary>
        /// The type of source that caused this stat modification (e.g., player, environment, ability).
        /// </summary>
        public ModificationSource SourceType;

        #endregion

        #region IEquatable Implementation

        /// <summary>
        /// Compares this RuntimeStat instance to another for equality.
        /// Two instances are considered equal if both their statHash and currentValue are the same.
        /// </summary>
        public bool Equals(RuntimeStat other)
        {
            return StatHash == other.StatHash &&
                   Mathf.Approximately(CurrentValue, other.CurrentValue) &&
                   SourcePlayerId == other.SourcePlayerId &&
                   SourceType == other.SourceType;
        }

        #endregion
    }

}
