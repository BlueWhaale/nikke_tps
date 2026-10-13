using System;
using UnityEngine;

namespace Blocks.Gameplay.Shooter
{
    public class ModularProjectile : MonoBehaviour
    {
        public GameObject visualNode;
        public bool ignoreStartValues;
        private IMovementBehavior movement;
        private IProjectileEffect effect;
        private ObjectPoolSystem pool;
        private bool launched;

        private void Awake()
        {
            movement = GetComponent<IMovementBehavior>();
            effect = GetComponent<IProjectileEffect>();
            movement?.Initialize(this);
            effect?.Initialize(this);
        }

        public void SetPool(ObjectPoolSystem value) => pool = value;

        public void LaunchWithContext(Vector3 position, Vector3 direction, Vector3 initialVelocity,
            ModularWeapon weapon, ShootingContext context, GameObject owner = null)
        {
            movement?.SetupMovement(position, direction, initialVelocity);
            effect?.Setup(owner, weapon, context);
            if (effect != null) effect.OnEffectComplete += HandleEffectComplete;
            launched = true;
            visualNode?.SetActive(true);
            movement?.ApplyInitialState();
            effect?.OnLaunch();
        }

        private void Update()
        {
            if (!launched) return;
            movement?.CheckBoundary();
            effect?.ProcessUpdate();
        }

        private void HandleEffectComplete(ModularProjectile projectile)
        {
            if (!launched) return;
            launched = false;
            if (pool != null) pool.ReturnToPool(gameObject);
            else Destroy(gameObject);
        }

        private void OnDisable()
        {
            launched = false;
            if (effect != null)
            {
                effect.OnEffectComplete -= HandleEffectComplete;
                effect.Cleanup();
            }
            var body = GetComponent<Rigidbody>();
            if (body != null) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
            visualNode?.SetActive(false);
        }
    }
}
