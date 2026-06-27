using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns enemy prefabs over time. Spawns at random spawn points (or at the spawner's
/// own position if none are set), caps how many can be alive at once, and optionally
/// hands each new enemy a set of patrol waypoints.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [Header("What to spawn")]
    [SerializeField] private EnemyController enemyPrefab;

    [Tooltip("Where enemies can appear. If empty, they spawn at this spawner's position.")]
    [SerializeField] private Transform[] spawnPoints;

    [Tooltip("Patrol waypoints handed to every spawned enemy. Leave empty for stationary enemies.")]
    [SerializeField] private Transform[] patrolWaypoints;

    [Header("Squad (varied speeds)")]
    [Tooltip("If true, each spawned enemy gets a random speed between the min/max below.")]
    [SerializeField] private bool randomizeSpeed = true;

    [SerializeField] private float minSpeed = 1.5f;
    [SerializeField] private float maxSpeed = 3.5f;

    [Header("Timing")]
    [Tooltip("Seconds between spawns.")]
    [SerializeField] private float spawnInterval = 3f;

    [Tooltip("How many enemies to spawn immediately on start.")]
    [SerializeField] private int initialSpawnCount = 1;

    [Header("Limits")]
    [Tooltip("Max enemies alive at once from this spawner. 0 or less = no cap.")]
    [SerializeField] private int maxAlive = 5;

    [Tooltip("Total enemies this spawner will ever create. 0 or less = unlimited.")]
    [SerializeField] private int maxTotal = 0;

    private readonly List<GameObject> _alive = new List<GameObject>();
    private float _nextSpawnTime;
    private int _totalSpawned;

    private void Start()
    {
        for (int i = 0; i < initialSpawnCount; i++)
            TrySpawn();

        _nextSpawnTime = Time.time + spawnInterval;
    }

    private void Update()
    {
        // Drop references to enemies that have been destroyed.
        _alive.RemoveAll(e => e == null);

        if (Time.time >= _nextSpawnTime)
        {
            TrySpawn();
            _nextSpawnTime = Time.time + spawnInterval;
        }
    }

    private void TrySpawn()
    {
        if (enemyPrefab == null)
        {
            Debug.LogWarning($"{name}: No enemy prefab assigned to the EnemySpawner.", this);
            return;
        }

        if (maxTotal > 0 && _totalSpawned >= maxTotal)
            return;

        if (maxAlive > 0 && _alive.Count >= maxAlive)
            return;

        Vector3 position = GetSpawnPosition();
        EnemyController enemy = Instantiate(enemyPrefab, position, Quaternion.identity);

        if (patrolWaypoints != null && patrolWaypoints.Length > 0)
            enemy.SetWaypoints(patrolWaypoints);

        if (randomizeSpeed)
            enemy.SetMoveSpeed(Random.Range(minSpeed, maxSpeed));

        _alive.Add(enemy.gameObject);
        _totalSpawned++;
    }

    private Vector3 GetSpawnPosition()
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
            return transform.position;

        Transform point = spawnPoints[Random.Range(0, spawnPoints.Length)];
        return point != null ? point.position : transform.position;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;

        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Gizmos.DrawWireSphere(transform.position, 0.35f);
            return;
        }

        foreach (Transform point in spawnPoints)
        {
            if (point != null)
                Gizmos.DrawWireSphere(point.position, 0.35f);
        }
    }
}
