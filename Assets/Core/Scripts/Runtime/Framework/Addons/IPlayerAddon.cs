namespace Blocks.Gameplay.Core
{
    public interface IPlayerAddon
    {
        /// <summary>
        /// Called once by the CorePlayerManager in Awake to provide a reference to itself.
        /// </summary>
        void Initialize(CorePlayerManager playerManager);

        void OnPlayerSpawn();

        void OnPlayerDespawn();

        /// <summary>
        /// Called when the player's life state changes (e.g., Alive -> Eliminated, Eliminated -> Respawned).
        /// Replaces the old OnEliminated method for granular state control.
        /// </summary>
        void OnLifeStateChanged(PlayerLifeState previousState, PlayerLifeState newState);
    }
}
