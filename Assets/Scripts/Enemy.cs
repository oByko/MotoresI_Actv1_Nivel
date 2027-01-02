using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

[RequireComponent(typeof(CharacterController))]
public class Enemy : MonoBehaviour
{
    public enum EnemyBehavior
    {
        RelentlessChase,
        PatrolAndChase
    }

    [SerializeField] private EnemyBehavior behavior = EnemyBehavior.PatrolAndChase;
    [SerializeField] private int maxHealth = 2;
    [SerializeField] private float moveSpeed = 1.5f;
    [SerializeField] private float returnSpeed = 3f;

    [SerializeField] private float detectionRadius = 3f;
    [SerializeField] private float maxVerticalDetection = 3f;
    [SerializeField] private bool instantResetOnRespawn = true;

    [SerializeField] private Vector3 patrolOffset = new Vector3(0f, 0f, 0f);
    [SerializeField] private float patrolSpeed = 1f;
    [SerializeField] private float loseSightRadius = 4f;
    [SerializeField] private float stuckTimeout = 0.75f;

    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float gravity = -25f;
    [SerializeField] private float groundCheckMargin = 0.12f;

    [SerializeField] private Renderer enemyRenderer;
    [SerializeField] private Color hitColor = Color.white;
    [SerializeField] private float hitFlashDuration = 0.12f;

    private CharacterController controller;
    private int currentHealth;
    private Vector3 startPosition;
    private bool movingToEnd = true;
    private bool isChasing = false;
    public static readonly List<Enemy> ActiveEnemies = new List<Enemy>();
    public static event Action<Enemy> OnEnemyDefeated;
    private bool isDead = false;
    public bool IsChasing => isChasing;
    private float verticalVelocity;
    private float stuckTimer;

    private Transform player;
    private Material instanceMaterial;
    private Color originalColor;
    private string colorPropertyName = "_Color";
    private bool hasColorProperty;
    private Coroutine flashCoroutine;

    private void Awake()
    {
        currentHealth = maxHealth;
        startPosition = transform.position;
        controller = GetComponent<CharacterController>();

        if (controller == null)
        {
            Debug.LogError($"Falta CharacterController en {name}. Añádelo desde el Inspector.");
            enabled = false;
            return;
        }

        if (GetComponent<Rigidbody>() != null)
        {
            Debug.LogWarning($"Quita el Rigidbody de {name}: no debe convivir con CharacterController.");
        }

        foreach (Collider col in GetComponents<Collider>())
        {
            if (!(col is CharacterController))
            {
                col.isTrigger = true;
            }
        }

        if (enemyRenderer == null)
        {
            enemyRenderer = GetComponentInChildren<Renderer>();
        }

        if (enemyRenderer != null)
        {
            instanceMaterial = enemyRenderer.material;
            if (instanceMaterial.HasProperty("_BaseColor"))
            {
                colorPropertyName = "_BaseColor";
                originalColor = instanceMaterial.GetColor("_BaseColor");
                hasColorProperty = true;
            }
            else if (instanceMaterial.HasProperty("_Color"))
            {
                colorPropertyName = "_Color";
                originalColor = instanceMaterial.GetColor("_Color");
                hasColorProperty = true;
            }
        }
    }

    private void OnEnable()
    {
        if (!ActiveEnemies.Contains(this))
        {
            ActiveEnemies.Add(this);
        }
        RespawnManager.OnPlayerRespawned += HandlePlayerRespawn;
    }

    private void OnDisable()
    {
        ActiveEnemies.Remove(this);
        RespawnManager.OnPlayerRespawned -= HandlePlayerRespawn;
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }
    }

    private void Update()
    {
        if (transform.position.y < startPosition.y - 20f)
        {
            controller.enabled = false;
            transform.position = startPosition;
            verticalVelocity = 0f;
            isChasing = false;
            controller.enabled = true;
            return;
        }

        if (behavior == EnemyBehavior.RelentlessChase)
        {
            UpdateRelentlessChase();
        }
        else
        {
            UpdatePatrolAndChase();
        }
    }

    private void UpdateRelentlessChase()
    {
        if (!isChasing && IsPlayerInRange(detectionRadius, true))
        {
            isChasing = true;
            stuckTimer = 0f;
        }

        if (isChasing)
        {
            ChasePlayer();
        }
        else
        {
            MoveHorizontallyTowards(startPosition, returnSpeed);
        }
    }

    private void UpdatePatrolAndChase()
    {
        if (!isChasing)
        {
            if (IsPlayerInRange(detectionRadius, true))
            {
                isChasing = true;
                stuckTimer = 0f;
            }
        }
        else
        {
            float loseRadius = Mathf.Max(loseSightRadius, detectionRadius);
            if (!IsPlayerInRange(loseRadius, false))
            {
                isChasing = false;
                stuckTimer = 0f;
            }
        }

        if (isChasing)
        {
            ChasePlayer();
        }
        else
        {
            UpdatePatrol();
        }
    }

    private bool IsPlayerInRange(float radius, bool checkVertical)
    {
        if (player == null) return false;

        Vector3 toPlayer = player.position - transform.position;
        float verticalDiff = Mathf.Abs(toPlayer.y);
        toPlayer.y = 0f;

        if (checkVertical && verticalDiff > maxVerticalDetection)
        {
            return false;
        }

        return toPlayer.sqrMagnitude <= radius * radius;
    }

    private void ChasePlayer()
    {
        if (player == null)
        {
            ApplyGravityOnly();
            return;
        }

        MoveHorizontallyTowards(player.position, moveSpeed);
    }

    private void UpdatePatrol()
    {
        Vector3 destination = movingToEnd ? startPosition + patrolOffset : startPosition;
        bool reached = MoveHorizontallyTowards(destination, patrolSpeed);

        if (reached || stuckTimer >= stuckTimeout)
        {
            movingToEnd = !movingToEnd;
            stuckTimer = 0f;
        }
    }

    private bool MoveHorizontallyTowards(Vector3 targetPos, float speed)
    {
        Vector3 toTarget = new Vector3(targetPos.x - transform.position.x, 0f, targetPos.z - transform.position.z);
        float dist = toTarget.magnitude;

        if (dist <= 0.1f)
        {
            stuckTimer = 0f;
            ApplyGravityOnly();
            return true;
        }

        Vector3 horizontalDir = toTarget / dist;
        float step = Mathf.Min(speed * Time.deltaTime, dist);
        Vector3 horizontalMove = horizontalDir * step;

        Vector3 posBefore = transform.position;
        UpdateGravity();
        controller.Move(horizontalMove + Vector3.up * (verticalVelocity * Time.deltaTime));

        Vector3 horizontalDelta = new Vector3(transform.position.x - posBefore.x, 0f, transform.position.z - posBefore.z);
        bool hitSide = (controller.collisionFlags & CollisionFlags.Sides) != 0;

        if (hitSide && horizontalDelta.magnitude < step * 0.2f)
        {
            stuckTimer += Time.deltaTime;
        }
        else
        {
            stuckTimer = 0f;
        }

        return false;
    }

    private void UpdateGravity()
    {
        bool onGround = CheckGround();
        if (onGround || controller.isGrounded)
        {
            if (verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }
    }

    private void ApplyGravityOnly()
    {
        UpdateGravity();
        controller.Move(Vector3.up * (verticalVelocity * Time.deltaTime));
    }

    private bool CheckGround()
    {
        if (verticalVelocity > 0.1f || groundLayer.value == 0) return false;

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
            return hit.normal.y > 0.5f;
        }

        return false;
    }

    private void HandlePlayerRespawn()
    {
        isChasing = false;
        movingToEnd = true;
        stuckTimer = 0f;

        if (instantResetOnRespawn)
        {
            TeleportTo(startPosition);
        }
    }

    private void TeleportTo(Vector3 position)
    {
        if (controller != null) controller.enabled = false;
        transform.position = position;
        verticalVelocity = 0f;
        Physics.SyncTransforms();
        if (controller != null) controller.enabled = true;
    }

    public void TakeDamage(int amount)
    {
        if (isDead) return;

        currentHealth -= amount;

        if (currentHealth <= 0)
        {
            isDead = true;
            OnEnemyDefeated?.Invoke(this);
            Destroy(gameObject);
            return;
        }

        if (hasColorProperty)
        {
            if (flashCoroutine != null) StopCoroutine(flashCoroutine);
            flashCoroutine = StartCoroutine(FlashHit());
        }
    }

    private IEnumerator FlashHit()
    {
        instanceMaterial.SetColor(colorPropertyName, hitColor);
        yield return new WaitForSeconds(hitFlashDuration);
        instanceMaterial.SetColor(colorPropertyName, originalColor);
        flashCoroutine = null;
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        TryDamagePlayer(hit.gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        TryDamagePlayer(other.gameObject);
    }

    private void TryDamagePlayer(GameObject hitObject)
    {
        if (!hitObject.CompareTag("Player")) return;

        if (RespawnManager.Instance != null)
        {
            RespawnManager.Instance.RespawnPlayer(hitObject);
        }
    }

    private void OnDestroy()
    {
        if (instanceMaterial != null)
        {
            Destroy(instanceMaterial);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = Application.isPlaying ? startPosition : transform.position;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        if (behavior == EnemyBehavior.PatrolAndChase)
        {
            Gizmos.color = Color.yellow;
            Vector3 dest = origin + patrolOffset;
            Gizmos.DrawLine(origin, dest);
            Gizmos.DrawWireSphere(dest, 0.35f);

            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireSphere(transform.position, Mathf.Max(loseSightRadius, detectionRadius));
        }
    }
}