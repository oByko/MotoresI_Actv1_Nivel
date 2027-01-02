using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlayerAttack : MonoBehaviour
{
    [SerializeField] private int attackDamage = 1;
    [SerializeField] private float attackRange = 1.6f;
    [SerializeField] private float attackForwardOffset = 1.2f;
    [SerializeField] private float attackCooldown = 0.35f;
    [SerializeField] private LayerMask targetLayers = ~0;

    [SerializeField] private GameObject attackVisual;
    [SerializeField] private float visualDuration = 0.14f;

    private Vector3 lastDirection = Vector3.forward;
    private float cooldownTimer;
    private Coroutine visualCoroutine;
    private readonly HashSet<Enemy> hitEnemies = new HashSet<Enemy>();

    private void Start()
    {
        if (attackVisual != null)
        {
            attackVisual.SetActive(false);
        }
    }

    public int CurrentDamage => attackDamage;

    public void SetAttackDamage(int newDamage)
    {
        if (newDamage > attackDamage)
        {
            attackDamage = newDamage;
            Debug.Log($"Daño de ataque mejorado a: {attackDamage}");
        }
    }

    private void Update()
    {
        if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.deltaTime;
        }

        Vector2 moveInput = ReadMoveInput();
        if (moveInput.sqrMagnitude > 0.01f)
        {
            lastDirection = new Vector3(moveInput.x, 0f, moveInput.y).normalized;
        }

        if (ReadAttackPressed() && cooldownTimer <= 0f)
        {
            PerformAttack();
        }
    }

    private void PerformAttack()
    {
        cooldownTimer = attackCooldown;
        Vector3 hitCenter = transform.position + lastDirection * attackForwardOffset;

        if (attackVisual != null)
        {
            attackVisual.transform.position = hitCenter;
            attackVisual.transform.localScale = Vector3.one * (attackRange * 2f);
            if (visualCoroutine != null) StopCoroutine(visualCoroutine);
            visualCoroutine = StartCoroutine(ShowAttackVisual());
        }

        hitEnemies.Clear();
        Collider[] hits = Physics.OverlapSphere(hitCenter, attackRange, targetLayers, QueryTriggerInteraction.Collide);
        foreach (Collider hit in hits)
        {
            Enemy enemy = hit.GetComponentInParent<Enemy>();
            if (enemy != null && hitEnemies.Add(enemy))
            {
                enemy.TakeDamage(attackDamage);
            }
        }
    }

    private IEnumerator ShowAttackVisual()
    {
        attackVisual.SetActive(true);
        yield return new WaitForSeconds(visualDuration);
        attackVisual.SetActive(false);
        visualCoroutine = null;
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
        return input;
    }

    private bool ReadAttackPressed()
    {
#if ENABLE_INPUT_SYSTEM
        bool mouseAttack = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool keyAttack = Keyboard.current != null && (Keyboard.current.fKey.wasPressedThisFrame || Keyboard.current.jKey.wasPressedThisFrame);
        return mouseAttack || keyAttack;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.J);
#else
        return false;
#endif
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 dir = Application.isPlaying ? lastDirection : Vector3.forward;
        Gizmos.DrawWireSphere(transform.position + dir * attackForwardOffset, attackRange);
    }
}
