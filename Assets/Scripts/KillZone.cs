using UnityEngine;

public class KillZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        if (RespawnManager.Instance != null)
        {
            RespawnManager.Instance.RespawnPlayer(other.gameObject);
        }
    }
}
