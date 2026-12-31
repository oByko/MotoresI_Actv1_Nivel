using UnityEngine;

public class RespawnManager : MonoBehaviour
{
    public static RespawnManager Instance { get; private set; }

    public static event System.Action OnPlayerRespawned;

    [Header("Referencias")]
    [SerializeField] private Transform initialSpawnPoint;
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private GameObject player;

    [SerializeField] private bool teleportOnStart = false;

    private Transform currentSpawnPoint;
    private int currentCheckpointOrder = 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        currentSpawnPoint = initialSpawnPoint;
    }

    private void Start()
    {
        if (teleportOnStart && player != null && initialSpawnPoint != null)
        {
            RespawnPlayer(player);
        }
    }

    public void SetCheckpoint(Transform newSpawnPoint, int orderIndex)
    {
        if (newSpawnPoint == null || orderIndex <= currentCheckpointOrder) return;

        currentSpawnPoint = newSpawnPoint;
        currentCheckpointOrder = orderIndex;
        Debug.Log($"Checkpoint {orderIndex} activado: {newSpawnPoint.name}");
    }

    public void RespawnPlayer(GameObject targetPlayer)
    {
        if (targetPlayer == null || currentSpawnPoint == null)
        {
            Debug.LogWarning("RespawnManager: falta el jugador o el SpawnPoint inicial.");
            return;
        }

        CharacterController cc = targetPlayer.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        targetPlayer.transform.position = currentSpawnPoint.position;

        PlayerController pc = targetPlayer.GetComponent<PlayerController>();
        if (pc != null) pc.ResetMotion();

        Physics.SyncTransforms();

        if (cc != null) cc.enabled = true;

        if (cameraFollow != null)
        {
            cameraFollow.SnapToTarget();
            OnPlayerRespawned?.Invoke();
        }
    }
}