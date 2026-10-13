using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace Blocks.Gameplay.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        [SerializeField] private GameObject playerPrefab;
        [SerializeField] private float respawnDelay = 5f;
        [SerializeField] private bool autoRespawn = true;
        [SerializeField] private List<Transform> spawnPoints;
        [SerializeField] private StatDepletedEvent onStatDepleted;
        [SerializeField] private RespawnStatusEvent onRespawnStatus;
        [SerializeField] private SoundDef respawnTimerSFX;
        private CorePlayerManager player;
        public ulong PlayerId => player != null ? player.PlayerId : 0;
        private Coroutine respawnRoutine;
        private Vector3 initialPosition;
        private Quaternion initialRotation;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private IEnumerator Start()
        {
            player = FindAnyObjectByType<CorePlayerManager>();
            if (player == null && playerPrefab != null)
                player = Instantiate(playerPrefab).GetComponent<CorePlayerManager>();
            if (player == null)
            {
                Debug.LogError("[GameManager] Assign a player prefab or add a player to the scene.", this);
                yield break;
            }
            initialPosition = player.transform.position;
            initialRotation = player.transform.rotation;
            PositionPlayer(0);
            player.PlayerState?.SetPlayerName("Player");
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            // Let the spawned player's Awake/Start methods initialize before restoring health.
            yield return null;
            RestoreHealth();
            onStatDepleted?.RegisterListener(HandleStatDepleted);
        }

        private void OnDestroy()
        {
            onStatDepleted?.UnregisterListener(HandleStatDepleted);
            if (Instance != this) return;
            Instance = null;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void HandleStatDepleted(StatDepletedPayload payload)
        {
            if (player == null || payload.playerId != player.PlayerId || payload.statID != StatKeys.Health) return;
            player.PlayerState?.SetLifeState(PlayerLifeState.Eliminated);
            if (autoRespawn && respawnRoutine == null) respawnRoutine = StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            float timer = respawnDelay;
            while (timer > 0f)
            {
                onRespawnStatus?.Raise(new RespawnStatusPayload
                {
                    playerId = player.PlayerId, message = "RESPAWNING IN",
                    subtext = Mathf.CeilToInt(timer).ToString(), showSubtext = true
                });
                if (respawnTimerSFX != null) CoreDirector.RequestAudio(respawnTimerSFX).Play();
                float interval = Mathf.Min(1f, timer);
                yield return new WaitForSeconds(interval);
                timer -= interval;
            }
            onRespawnStatus?.Raise(new RespawnStatusPayload { playerId = player.PlayerId, message = "", subtext = "" });
            PositionPlayer(spawnPoints != null && spawnPoints.Count > 0 ? Random.Range(0, spawnPoints.Count) : -1);
            RestoreHealth();
            player.PlayerState?.SetLifeState(PlayerLifeState.Respawned);
            respawnRoutine = null;
        }

        private void PositionPlayer(int index)
        {
            Transform spawn = spawnPoints != null && index >= 0 && index < spawnPoints.Count ? spawnPoints[index] : null;
            player.transform.rotation = spawn != null ? spawn.rotation : initialRotation;
            player.CoreMovement?.SetPosition(spawn != null ? spawn.position : initialPosition);
            player.CoreMovement?.ResetMovementForces();
        }

        private void RestoreHealth()
        {
            if (player.CoreStats == null) return;
            player.CoreStats.ModifyStat(StatKeys.Health, player.CoreStats.GetMaxValue(StatKeys.Health), player.PlayerId, ModificationSource.Regeneration);
        }
    }
}
