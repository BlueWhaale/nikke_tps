using UnityEngine;
using Blocks.Gameplay.Shooter;

namespace Nikke
{
    [CreateAssetMenu(menuName = "Nikke/Playable Character")]
    public sealed class PlayableCharacter : ScriptableObject
    {
        public string displayName;
        public GameObject playerPrefab;
        public WeaponLoadout startingLoadout;

        // Instantiate inactive so the loadout is assigned before player Awake/Start.
        public GameObject Spawn(Vector3 position, Quaternion rotation)
        {
            if (playerPrefab == null) throw new System.InvalidOperationException("Character needs a player prefab.");
            var staging = new GameObject("Character staging");
            staging.SetActive(false);
            var player = Instantiate(playerPrefab, position, rotation, staging.transform);
            var controller = player.GetComponent<WeaponController>();
            if (controller != null && startingLoadout != null)
                controller.Loadout = startingLoadout;
            player.transform.SetParent(null, true);
            Destroy(staging);
            return player;
        }
    }
}
