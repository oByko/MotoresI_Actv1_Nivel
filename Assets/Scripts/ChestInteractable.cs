using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ChestInteractable : MonoBehaviour
{
    [SerializeField] private string requiredKeyId = "Zona2";
    [SerializeField] private int newAttackDamage = 2;
    [SerializeField] private float interactionRadius = 2.8f;
    [SerializeField] private bool consumeKey = true;
    [SerializeField] private GameObject interactPrompt;

    private Transform player;
    private PlayerInventory playerInventory;
    private PlayerAttack playerAttack;
    private Camera mainCam;

    private void Start()
    {
        if (interactPrompt != null)
        {
            interactPrompt.SetActive(false);
        }

        mainCam = Camera.main;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerInventory = playerObj.GetComponent<PlayerInventory>();
            playerAttack = playerObj.GetComponent<PlayerAttack>();
        }
    }

    private void Update()
    {
        if (player == null) return;

        bool inRange = (player.position - transform.position).sqrMagnitude <= interactionRadius * interactionRadius;

        if (interactPrompt != null && interactPrompt.activeSelf != inRange)
        {
            interactPrompt.SetActive(inRange);
        }

        if (inRange && ReadInteractPressed())
        {
            TryOpen();
        }
    }

    private void LateUpdate()
    {
        if (interactPrompt != null && interactPrompt.activeSelf)
        {
            if (mainCam == null) mainCam = Camera.main;
            if (mainCam != null)
            {
                interactPrompt.transform.rotation = mainCam.transform.rotation;
            }
        }
    }

    private void TryOpen()
    {
        if (playerInventory == null)
        {
            Debug.LogWarning("Falta el componente PlayerInventory en PH_Player.");
            return;
        }

        if (!playerInventory.HasKey(requiredKeyId))
        {
            Debug.Log($"Necesitas la llave '{requiredKeyId}' para abrir {name}.");
            return;
        }

        if (consumeKey)
        {
            playerInventory.UseKey(requiredKeyId);
        }

        if (playerAttack != null)
        {
            playerAttack.SetAttackDamage(newAttackDamage);
            Debug.Log($"Cofre '{name}' abierto. Daño actual del jugador: {playerAttack.CurrentDamage}");
        }
        else
        {
            Debug.LogWarning("Falta el componente PlayerAttack en PH_Player.");
        }

        Destroy(gameObject);
    }

    private bool ReadInteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.E);
#else
        return false;
#endif
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionRadius);
    }
}