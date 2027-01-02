using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class KeyPickup : MonoBehaviour
{
    [SerializeField] private string keyId = "Zona2";
    [SerializeField] private float interactionRadius = 2.5f;
    [SerializeField] private GameObject interactPrompt;
    [SerializeField] private bool faceCamera = false;

    private Transform player;
    private PlayerInventory playerInventory;
    private Camera mainCam;
    private Vector3 promptWorldPos;
    private Quaternion promptWorldRot;
    private bool lockPromptTransform;

    private void Awake()
    {
        if (interactPrompt != null)
        {
            lockPromptTransform = interactPrompt.transform.IsChildOf(transform);
            promptWorldPos = interactPrompt.transform.position;
            promptWorldRot = interactPrompt.transform.rotation;
            interactPrompt.SetActive(false);
        }
    }

    private void Start()
    {
        mainCam = Camera.main;

        if (string.IsNullOrWhiteSpace(keyId))
        {
            Debug.LogWarning($"[{name}] El campo Key Id está vacío.");
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerInventory = playerObj.GetComponent<PlayerInventory>();
        }
        else
        {
            Debug.LogWarning($"[{name}] No se encontró ningún objeto con Tag 'Player'.");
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
            TryPickup();
        }
    }

    private void LateUpdate()
    {
        if (interactPrompt == null || !interactPrompt.activeSelf) return;

        if (lockPromptTransform)
        {
            interactPrompt.transform.position = promptWorldPos;
        }

        if (faceCamera)
        {
            if (mainCam == null) mainCam = Camera.main;
            if (mainCam != null)
            {
                interactPrompt.transform.rotation = mainCam.transform.rotation;
            }
        }
        else if (lockPromptTransform)
        {
            interactPrompt.transform.rotation = promptWorldRot;
        }
    }

    private void TryPickup()
    {
        if (playerInventory == null)
        {
            Debug.LogWarning("Falta el componente PlayerInventory en PH_Player.");
            return;
        }

        if (playerInventory.AddKey(keyId))
        {
            Debug.Log($"Llave recogida: {keyId}");
            if (interactPrompt != null)
            {
                Destroy(interactPrompt);
            }
            Destroy(gameObject);
        }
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
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactionRadius);
    }
}