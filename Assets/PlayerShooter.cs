using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lets the player shoot at enemies within a firing range (a radius around the player).
/// Auto-targets the nearest enemy inside the range and fires on a timer. Optionally
/// requires holding a key to fire. Attach to the Player.
/// </summary>
public class PlayerShooter : MonoBehaviour
{
    [Header("Firing range (the radius circle)")]
    [Tooltip("Enemies are only targeted within this radius around the player.")]
    [SerializeField] private float fireRange = 4f;

    [Header("Shooting")]
    [SerializeField] private PlayerProjectile projectilePrefab;

    [Tooltip("Where shots spawn. If empty, spawns at the player's position.")]
    [SerializeField] private Transform firePoint;

    [Tooltip("Shots per second.")]
    [SerializeField] private float fireRate = 2f;

    [Tooltip("Speed handed to each projectile.")]
    [SerializeField] private float projectileSpeed = 9f;

    [Header("Input")]
    [Tooltip("If true, fires automatically at any enemy in range. " +
             "If false, only fires while holding the fire key.")]
    [SerializeField] private bool autoFire = true;

    private float _nextFireTime;

    private void Update()
    {
        EnemyController target = FindNearestEnemyInRange();
        if (target == null)
            return;

        if (!autoFire && !FireKeyHeld())
            return;

        if (Time.time >= _nextFireTime)
        {
            FireAt(target.transform.position);
            _nextFireTime = Time.time + 1f / Mathf.Max(0.01f, fireRate);
        }
    }

    private bool FireKeyHeld()
    {
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && keyboard.spaceKey.isPressed;
    }

    private EnemyController FindNearestEnemyInRange()
    {
        EnemyController[] enemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);

        EnemyController nearest = null;
        float nearestSqr = fireRange * fireRange;

        foreach (EnemyController enemy in enemies)
        {
            float sqr = ((Vector2)(enemy.transform.position - transform.position)).sqrMagnitude;
            if (sqr <= nearestSqr)
            {
                nearestSqr = sqr;
                nearest = enemy;
            }
        }

        return nearest;
    }

    private void FireAt(Vector3 targetPos)
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning($"{name}: No PlayerProjectile prefab assigned to PlayerShooter.", this);
            return;
        }

        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
        Vector2 direction = ((Vector2)(targetPos - spawnPos)).normalized;

        PlayerProjectile shot = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
        shot.Launch(direction, projectileSpeed);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, fireRange);
    }
}
