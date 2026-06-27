using UnityEngine;

/// <summary>
/// The player's projectile. Flies in a set direction and destroys the first enemy
/// (any object with an EnemyController) it touches, then destroys itself.
///
/// Setup: needs a Collider2D (forced to trigger at runtime). A kinematic Rigidbody2D
/// is added automatically so trigger events fire reliably.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PlayerProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 9f;

    [Tooltip("Seconds before the shot disappears if it hits nothing.")]
    [SerializeField] private float lifeTime = 3f;

    [Tooltip("If a shot hits an object on these layers it is destroyed (e.g. walls).")]
    [SerializeField] private LayerMask obstacleLayers;

    private Vector2 _direction = Vector2.right;
    private Rigidbody2D _rb;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _rb.bodyType = RigidbodyType2D.Kinematic;
        _rb.gravityScale = 0f;
        GetComponent<Collider2D>().isTrigger = true;
    }

    /// <summary>Call right after spawning to set travel direction (and optionally speed).</summary>
    public void Launch(Vector2 direction, float? overrideSpeed = null)
    {
        _direction = direction.normalized;
        if (overrideSpeed.HasValue)
            speed = overrideSpeed.Value;

        float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        Destroy(gameObject, lifeTime);
    }

    private void FixedUpdate()
    {
        _rb.MovePosition(_rb.position + _direction * (speed * Time.fixedDeltaTime));
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Hit an enemy? Destroy it and this projectile.
        EnemyController enemy = other.GetComponentInParent<EnemyController>();
        if (enemy != null)
        {
            Destroy(enemy.gameObject);
            Destroy(gameObject);
            return;
        }

        // Hit a wall/obstacle? Just destroy the projectile.
        if (((1 << other.gameObject.layer) & obstacleLayers) != 0)
            Destroy(gameObject);
    }
}
