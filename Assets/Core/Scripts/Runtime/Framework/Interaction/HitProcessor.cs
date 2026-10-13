using UnityEngine;

namespace Blocks.Gameplay.Core
{
    public abstract class HitProcessor : MonoBehaviour, IHittable
    {
        public void OnHit(HitInfo info) => HandleHit(info);
        protected abstract void HandleHit(HitInfo info);
    }
}
