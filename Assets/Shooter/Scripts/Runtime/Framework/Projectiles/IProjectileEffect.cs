using System;
using UnityEngine;
namespace Blocks.Gameplay.Shooter
{
    public interface IProjectileEffect
    {
        void Initialize(ModularProjectile projectile);
        void Setup(GameObject owner, IWeapon sourceWeapon, ShootingContext context);
        void OnLaunch();
        void ProcessUpdate();
        void Cleanup();
        event Action<ModularProjectile> OnEffectComplete;
    }
}
