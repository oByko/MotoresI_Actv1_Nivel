using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ZoneGate : MonoBehaviour
{
    [SerializeField] private Transform enemiesParent;
    [SerializeField] private List<Enemy> enemies = new List<Enemy>();

    private readonly HashSet<Enemy> remainingEnemies = new HashSet<Enemy>();
    private int totalEnemies;
    private bool isUnlocked = false;

    private void Awake()
    {
        BoxCollider col = GetComponent<BoxCollider>();
        col.isTrigger = false;
    }

    private void OnEnable()
    {
        Enemy.OnEnemyDefeated += HandleEnemyDefeated;
    }

    private void OnDisable()
    {
        Enemy.OnEnemyDefeated -= HandleEnemyDefeated;
    }

    private void Start()
    {
        remainingEnemies.Clear();

        if (enemiesParent != null)
        {
            foreach (Enemy enemy in enemiesParent.GetComponentsInChildren<Enemy>(false))
            {
                remainingEnemies.Add(enemy);
            }
        }

        for (int i = 0; i < enemies.Count; i++)
        {
            if (enemies[i] != null)
            {
                remainingEnemies.Add(enemies[i]);
            }
        }

        totalEnemies = remainingEnemies.Count;

        if (totalEnemies == 0)
        {
            Debug.LogWarning($"[{name}] No hay enemigos asignados. La barrera se abrirá automáticamente.");
            UnlockZone();
        }
        else
        {
            Debug.Log($"[{name}] Barrera activa. Enemigos por eliminar: {totalEnemies}");
        }
    }

    private void HandleEnemyDefeated(Enemy defeatedEnemy)
    {
        if (isUnlocked) return;

        if (remainingEnemies.Remove(defeatedEnemy))
        {
            Debug.Log($"[{name}] Enemigo derrotado. Restantes: {remainingEnemies.Count}/{totalEnemies}");

            if (remainingEnemies.Count == 0)
            {
                UnlockZone();
            }
        }
    }

    private void UnlockZone()
    {
        isUnlocked = true;
        Debug.Log($"[{name}] ¡Zona desbloqueada!");
        gameObject.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;

        if (enemiesParent != null)
        {
            foreach (Enemy enemy in enemiesParent.GetComponentsInChildren<Enemy>(false))
            {
                Gizmos.DrawLine(transform.position, enemy.transform.position);
            }
        }

        for (int i = 0; i < enemies.Count; i++)
        {
            if (enemies[i] != null)
            {
                Gizmos.DrawLine(transform.position, enemies[i].transform.position);
            }
        }
    }
}