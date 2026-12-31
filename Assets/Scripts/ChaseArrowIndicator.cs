using System.Collections.Generic;
using UnityEngine;

public class ChaseArrowIndicator : MonoBehaviour
{
    [SerializeField] private GameObject arrowPrefab;
    [SerializeField] private float orbitRadius = 1.4f;
    [SerializeField] private float heightOffset = -0.5f;
    [SerializeField] private float minHorizontalDistance = 0.2f;

    private readonly Dictionary<Enemy, GameObject> arrows = new Dictionary<Enemy, GameObject>();
    private readonly List<Enemy> enemiesToRemove = new List<Enemy>();

    private void OnEnable()
    {
        RespawnManager.OnPlayerRespawned += ClearAllArrows;
    }

    private void OnDisable()
    {
        RespawnManager.OnPlayerRespawned -= ClearAllArrows;
        ClearAllArrows();
    }

    private void LateUpdate()
    {
        if (arrowPrefab == null) return;

        for (int i = 0; i < Enemy.ActiveEnemies.Count; i++)
        {
            Enemy enemy = Enemy.ActiveEnemies[i];
            if (enemy != null && enemy.isActiveAndEnabled && enemy.IsChasing && !arrows.ContainsKey(enemy))
            {
                GameObject arrow = Instantiate(arrowPrefab);
                arrows.Add(enemy, arrow);
            }
        }

        enemiesToRemove.Clear();
        foreach (KeyValuePair<Enemy, GameObject> pair in arrows)
        {
            Enemy enemy = pair.Key;
            GameObject arrow = pair.Value;

            if (enemy == null || !enemy.isActiveAndEnabled || !enemy.IsChasing)
            {
                if (arrow != null) Destroy(arrow);
                enemiesToRemove.Add(enemy);
                continue;
            }

            Vector3 toEnemy = enemy.transform.position - transform.position;
            toEnemy.y = 0f;

            if (toEnemy.sqrMagnitude < minHorizontalDistance * minHorizontalDistance)
            {
                arrow.SetActive(false);
                continue;
            }

            Vector3 dir = toEnemy.normalized;
            arrow.SetActive(true);
            arrow.transform.position = transform.position + dir * orbitRadius + Vector3.up * heightOffset;
            arrow.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        for (int i = 0; i < enemiesToRemove.Count; i++)
        {
            arrows.Remove(enemiesToRemove[i]);
        }
    }

    private void ClearAllArrows()
    {
        foreach (GameObject arrow in arrows.Values)
        {
            if (arrow != null) Destroy(arrow);
        }
        arrows.Clear();
    }
}