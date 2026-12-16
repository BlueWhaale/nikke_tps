using Blocks.Gameplay.Core;
using UnityEngine;

namespace Blocks.Gameplay.Shooter
{
    [DisallowMultipleComponent]
    public sealed class RaptureHitProcessor : HitProcessor
    {
        [Tooltip("Optional health receiver. Leave empty for an unlimited practice target.")]
        [SerializeField] private CoreStatsHandler health;
        [SerializeField] private Collider coreCollider;
        [SerializeField] private Collider[] additionalCoreColliders = System.Array.Empty<Collider>();
        [SerializeField] private Collider shieldCollider;
        [SerializeField, Min(1f)] private float shieldHealth = 100f;
        [SerializeField, Min(1f)] private float coreMultiplier = 2f;
        [SerializeField, Range(0f, 1f)] private float criticalChance = 0.15f;
        [SerializeField, Min(1f)] private float criticalMultiplier = 1.5f;
        [SerializeField] private bool immune;
        [SerializeField] private Font damageFont;

        private float remainingShieldHealth;

        public bool IsImmune
        {
            get => immune;
            set => immune = value;
        }

        private void Awake()
        {
            if (health == null)
            {
                health = GetComponent<CoreStatsHandler>();
            }
            remainingShieldHealth = shieldHealth;
        }

        protected override void HandleHit(HitInfo info)
        {
            if (!isActiveAndEnabled || (health != null && !health.IsAlive))
            {
                return;
            }

            Transform anchor = info.hitCollider != null ? info.hitCollider.transform : transform;
            if (immune)
            {
                DamageNumberOverlay.Show(damageFont, anchor, info.hitPoint, 0f, DamageNumberKind.Immune);
                return;
            }

            float damage = info.amount;
            if (damage <= 0f)
            {
                return;
            }

            bool coreHit = info.hitCollider != null &&
                (info.hitCollider == coreCollider || System.Array.IndexOf(additionalCoreColliders, info.hitCollider) >= 0);
            bool shieldHit = shieldCollider != null && info.hitCollider == shieldCollider;
            bool critical = criticalChance >= 1f || (criticalChance > 0f && Random.value < criticalChance);
            if (critical)
            {
                damage *= criticalMultiplier;
            }

            DamageNumberKind kind;
            if (shieldHit)
            {
                damage = Mathf.Min(damage, remainingShieldHealth);
                remainingShieldHealth -= damage;
                if (remainingShieldHealth <= 0f)
                {
                    shieldCollider.enabled = false;
                }
                kind = DamageNumberKind.Shield;
            }
            else
            {
                if (coreHit)
                {
                    damage *= coreMultiplier;
                }
                if (health != null)
                {
                    float previousHealth = health.GetCurrentValue(StatKeys.Health);
                    health.ModifyStat(StatKeys.Health, -damage, info.attackerId, ModificationSource.Damage);
                    damage = previousHealth - health.GetCurrentValue(StatKeys.Health);
                }
                kind = coreHit
                    ? (critical ? DamageNumberKind.CoreCritical : DamageNumberKind.Core)
                    : (critical ? DamageNumberKind.Critical : DamageNumberKind.Normal);
            }

            if (damage > 0f)
            {
                DamageNumberOverlay.Show(damageFont, anchor, info.hitPoint, damage, kind);
            }
        }
    }
}
