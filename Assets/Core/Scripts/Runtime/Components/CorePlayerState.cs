using System;
using UnityEngine;

namespace Blocks.Gameplay.Core
{
    public enum PlayerLifeState : byte { InitialSpawn, Eliminated, Respawned }

    public class CorePlayerState : MonoBehaviour
    {
        [SerializeField] private PlayerStateEvent onPlayerStateChangedGlobal;
        public string PlayerName { get; private set; } = "Player";
        public PlayerLifeState LifeState { get; private set; } = PlayerLifeState.InitialSpawn;
        public bool IsActive => LifeState != PlayerLifeState.Eliminated;
        public event Action<string> OnNameChanged;
        public event Action<PlayerLifeState> OnLifeStateChanged;

        public void SetPlayerName(string newName)
        {
            if (string.IsNullOrEmpty(newName) || newName == PlayerName) return;
            PlayerName = newName;
            OnNameChanged?.Invoke(newName);
        }

        public void SetLifeState(PlayerLifeState newState)
        {
            if (LifeState == newState) return;
            var previous = LifeState;
            LifeState = newState;
            OnLifeStateChanged?.Invoke(newState);
            onPlayerStateChangedGlobal?.Raise(new PlayerStatePayload
            {
                playerId = EntityId.ToULong(gameObject.GetEntityId()),
                oldState = previous, newState = newState
            });
        }
    }
}
