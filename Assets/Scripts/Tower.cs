using UnityEngine;

/// <summary>
/// A stationary tower (shape) that finds the player, and when the player is within
/// range, fires projectiles at them on a timer. Attach to a tower GameObject and
/// assign a Projectile prefab.
/// </summary>
public class Tower : MonoBehaviour
{
    [Header("Targeting")]
    [Tooltip("Tag of the object to shoot at.")]
    [SerializeField] private string targetTag = "Player";

    [Tooltip("Only fires when the target is within this distance. 0 or less = unlimited range.")]
    [SerializeField] private float detectionRange = 8f;

    [Tooltip("If true, leads slightly toward where the player is now (snapshot per shot). " +
             "If false, fires straight at the player's position at the moment of firing.")]
    [SerializeField] private bool aimAtTarget = true;

    [Header("Firing")]
    [SerializeField] private Projectile projectilePrefab;

    [Tooltip("Where projectiles spawn. If empty, spawns at the tower's position.")]
    [SerializeField] private Transform firePoint;

    [Tooltip("Shots per second.")]
    [SerializeField] private float fireRate = 1f;

    [Tooltip("Speed handed to each projectile when it spawns.")]
    [SerializeField] private float projectileSpeed = 6f;

    [Header("Visuals (optional)")]
    [Tooltip("Rotate this transform to face the target (e.g. a barrel). Leave empty to skip.")]
    [SerializeField] private Transform rotatingPart;

    private Transform _target;
    private float _nextFireTime;

    private void Update()
    {
        AcquireTarget();

        if (_target == null)
            return;

        if (!InRange(_target.position))
            return;

        if (rotatingPart != null)
            FaceTarget(_target.position);

        if (Time.time >= _nextFireTime)
        {
            Fire();
            _nextFireTime = Time.time + 1f / Mathf.Max(0.01f, fireRate);
        }
    }

    private void AcquireTarget()
    {
        if (_target != null)
            return;

        GameObject found = GameObject.FindGameObjectWithTag(targetTag);
        if (found != null)
            _target = found.transform;
    }

    private bool InRange(Vector3 targetPos)
    {
        if (detectionRange <= 0f)
            return true;

        return Vector2.Distance(GetSpawnPosition(), targetPos) <= detectionRange;
    }

    private void Fire()
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning($"{name}: No Projectile prefab assigned to the Tower.", this);
            return;
        }

        Vector3 spawnPos = GetSpawnPosition();
        Vector2 direction = aimAtTarget
            ? ((Vector2)(_target.position - spawnPos)).normalized
            : Vector2.right;

        Projectile projectile = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
        projectile.Launch(direction, projectileSpeed);
    }

    private void FaceTarget(Vector3 targetPos)
    {
        Vector2 dir = targetPos - rotatingPart.position;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        rotatingPart.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private Vector3 GetSpawnPosition()
    {
        return firePoint != null ? firePoint.position : transform.position;
    }

    // Draws the detection range in the Scene view for easy tuning.
    private void OnDrawGizmosSelected()
    {
        if (detectionRange <= 0f)
            return;

        Gizmos.color = Color.red;
        Vector3 center = firePoint != null ? firePoint.position : transform.position;
        Gizmos.DrawWireSphere(center, detectionRange);
    }
}
