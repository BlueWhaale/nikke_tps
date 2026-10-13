using UnityEngine;
using System.Collections;
using Blocks.Gameplay.Core;

namespace Blocks.Gameplay.Platformer
{
    public class FinishLineEffect : MonoBehaviour, IInteractionEffect
    {
        [SerializeField] private int priority;
        [SerializeField] private NotificationEvent onPlayerFinished;
        public int Priority => priority;
        public IEnumerator ApplyEffect(GameObject interactor, GameObject interactable)
        {
            onPlayerFinished?.Raise(new NotificationPayload { message = "Course complete!" });
            yield break;
        }
        public void CancelEffect(GameObject interactor) { }
    }
}
