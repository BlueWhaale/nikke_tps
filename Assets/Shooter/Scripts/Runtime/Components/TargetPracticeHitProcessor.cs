using UnityEngine;
using Blocks.Gameplay.Core;
using UnityEngine.Playables;

namespace Blocks.Gameplay.Shooter
{
    /// <summary>
    /// A hit processor for target practice objects that plays a Timeline animation when hit.
    /// Optionally plays a sound and spawns VFX.
    /// </summary>
    public class TargetPracticeHitProcessor : HitProcessor
    {
        #region Fields & Properties

        [Header("Timeline Settings")]
        [Tooltip("The PlayableDirector that controls the timeline to play when hit.")]
        [SerializeField] private PlayableDirector playableDirector;

        [Header("Audio Settings")]
        [Tooltip("Optional sound to play when hit.")]
        [SerializeField] private SoundDef hitSound;

        [Header("VFX Settings")]
        [Tooltip("Optional VFX prefab to spawn when hit.")]
        [SerializeField] private GameObject hitVfxPrefab;

        [Tooltip("Duration before the VFX is destroyed.")]
        [SerializeField] private float vfxDuration = 2f;

        #endregion

        #region Protected Methods

        /// <summary>
        /// </summary>
        /// <param name="info">Contains information about the hit, including the hit point location.</param>
        protected override void HandleHit(HitInfo info)
        {
            PlayHitEffectsLocal(info.hitPoint);
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Resets and replays the timeline from the beginning to ensure the animation plays every time.
        /// </summary>
        /// <param name="hitPoint">The world position where the hit occurred, used for positioning audio and VFX.</param>

        private void PlayHitEffectsLocal(Vector3 hitPoint)
        {
            if (playableDirector != null)
            {
                // Reset timeline to beginning and replay to ensure animation triggers on each hit
                playableDirector.Stop();
                playableDirector.time = 0;
                playableDirector.Play();
            }

            if (hitSound != null)
            {
                CoreDirector.RequestAudio(hitSound)
                    .WithPosition(hitPoint)
                    .Play();
            }

            if (hitVfxPrefab != null)
            {
                CoreDirector.CreatePrefabEffect(hitVfxPrefab)
                    .WithPosition(hitPoint)
                    .WithDuration(vfxDuration)
                    .Create();
            }
        }

        #endregion
    }
}

