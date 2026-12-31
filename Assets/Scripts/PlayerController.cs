using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float groundAcceleration = 50f;
    [SerializeField] private float airAcceleration = 25f;

    [Header("Salto y gravedad")]
    [SerializeField] private float jumpHeight = 2.4f;
    [SerializeField] private float gravity = -25f;
    [SerializeField] private float fallGravityMultiplier = 1.4f;
    [SerializeField, Range(0.1f, 1f)] private float jumpCutMultiplier = 0.5f;
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.12f;

    [Header("Detección de suelo")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float groundCheckMargin = 0.12f;

    [Header("Visual opcional (cuando pongas el sprite 2D)")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    private CharacterController controller;
    private Vector3 horizontalVelocity;
    private float verticalVelocity;
    private float coyoteCounter;
    private float jumpBufferCounter;
    private bool isGrounded;

    private Transform currentPlatform;
    private Vector3 lastPlatformPosition;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        Vector2 moveInput = ReadMoveInput();
        bool jumpPressed = ReadJumpPressed();
        bool jumpReleased = ReadJumpReleased();

        MovingPlatform hitPlatform = null;
        isGrounded = CheckGround(out hitPlatform);

        if (isGrounded)
        {
            coyoteCounter = coyoteTime;
            if (verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }
        }
        else
        {
            coyoteCounter -= Time.deltaTime;
        }

        if (jumpPressed)
        {
            jumpBufferCounter = jumpBufferTime;
        }
        else
        {
            jumpBufferCounter -= Time.deltaTime;
        }

        // Seguimiento de plataforma móvil sin emparentar al jugador
        Vector3 platformDelta = Vector3.zero;
        if (isGrounded && hitPlatform != null)
        {
            if (currentPlatform == hitPlatform.transform)
            {
                platformDelta = currentPlatform.position - lastPlatformPosition;
            }
            else
            {
                currentPlatform = hitPlatform.transform;
            }
            lastPlatformPosition = currentPlatform.position;
        }
        else
        {
            currentPlatform = null;
        }

        // Movimiento horizontal con inercia ligera
        Vector3 targetVelocity = new Vector3(moveInput.x, 0f, moveInput.y) * moveSpeed;
        float accel = isGrounded ? groundAcceleration : airAcceleration;
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, accel * Time.deltaTime);

        // Voltear el sprite 2D si ya está asignado
        if (spriteRenderer != null && Mathf.Abs(moveInput.x) > 0.05f)
        {
            spriteRenderer.flipX = moveInput.x < 0f;
        }

        // Salto con coyote time y jump buffer
        if (jumpBufferCounter > 0f && coyoteCounter > 0f)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
            isGrounded = false;
            currentPlatform = null;
        }

        // Altura variable al soltar Espacio antes de tiempo
        if (jumpReleased && verticalVelocity > 0f)
        {
            verticalVelocity *= jumpCutMultiplier;
        }

        // Gravedad ligeramente mayor al caer para que el salto se sienta firme
        float currentGravity = verticalVelocity < 0f ? gravity * fallGravityMultiplier : gravity;
        verticalVelocity += currentGravity * Time.deltaTime;

        Vector3 finalMove = platformDelta + (horizontalVelocity + Vector3.up * verticalVelocity) * Time.deltaTime;
        controller.Move(finalMove);

        // Cortar impulso si golpea algo por arriba
        if ((controller.collisionFlags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
        {
            verticalVelocity = 0f;
        }
    }

    private bool CheckGround(out MovingPlatform platform)
    {
        platform = null;
        if (verticalVelocity > 0.1f) return false;

        Vector3 scaledCenter = Vector3.Scale(controller.center, transform.lossyScale);
        float maxHorizScale = Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
        float radius = controller.radius * maxHorizScale;
        float height = Mathf.Max(controller.height * Mathf.Abs(transform.lossyScale.y), radius * 2f);

        float castRadius = radius * 0.85f;
        float lift = 0.1f;
        Vector3 bottomPos = transform.position + scaledCenter - Vector3.up * (height * 0.5f);
        Vector3 sphereOrigin = bottomPos + Vector3.up * (castRadius + lift);
        float castDistance = lift + controller.skinWidth + groundCheckMargin;

        if (Physics.SphereCast(sphereOrigin, castRadius, Vector3.down, out RaycastHit hit, castDistance, groundLayer, QueryTriggerInteraction.Ignore))
        {
            if (hit.normal.y > 0.5f)
            {
                platform = hit.collider.GetComponentInParent<MovingPlatform>();
                return true;
            }
        }

        return false;
    }

    private Vector2 ReadMoveInput()
    {
        Vector2 input = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input.x += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input.x -= 1f;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) input.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) input.y -= 1f;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        input.x = Input.GetAxisRaw("Horizontal");
        input.y = Input.GetAxisRaw("Vertical");
#endif
        if (input.sqrMagnitude > 1f) input.Normalize();
        return input;
    }

    private bool ReadJumpPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetButtonDown("Jump");
#else
        return false;
#endif
    }

    private bool ReadJumpReleased()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.wasReleasedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetButtonUp("Jump");
#else
        return false;
#endif
    }

    public void ResetMotion()
    {
        horizontalVelocity = Vector3.zero;
        verticalVelocity = 0f;
        currentPlatform = null;
    }
}
