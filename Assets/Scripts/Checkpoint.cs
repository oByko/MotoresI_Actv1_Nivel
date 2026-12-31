using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class Checkpoint : MonoBehaviour
{
    [SerializeField] private int orderIndex = 1;
    [SerializeField] private Transform respawnPoint;

    [SerializeField] private Renderer indicatorRenderer;
    [SerializeField] private Material inactiveMaterial;
    [SerializeField] private Material activeMaterial;

    private bool isActivated = false;

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private void Start()
    {
        if (indicatorRenderer != null && inactiveMaterial != null)
        {
            indicatorRenderer.sharedMaterial = inactiveMaterial;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isActivated || !other.CompareTag("Player")) return;

        isActivated = true;
        Transform targetPoint = respawnPoint != null ? respawnPoint : transform;

        if (RespawnManager.Instance != null)
        {
            RespawnManager.Instance.SetCheckpoint(targetPoint, orderIndex);
        }
        else
        {
            Debug.LogWarning("No hay ningún RespawnManager en la escena.");
        }

        if (indicatorRenderer != null && activeMaterial != null)
        {
            indicatorRenderer.sharedMaterial = activeMaterial;
        }
    }

    private void OnDrawGizmos()
    {
        Transform point = respawnPoint != null ? respawnPoint : transform;
        Gizmos.color = isActivated ? Color.green : Color.cyan;
        Gizmos.DrawWireSphere(point.position, 0.5f);
    }
}
