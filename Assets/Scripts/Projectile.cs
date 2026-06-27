using UnityEngine;

/// <summary>
/// A projectile (shape) fired by a Tower. Flies in a set direction at constant speed,
/// damages the player on contact, and destroys itself after a lifetime or on impact.
///
/// Setup: needs a Collider2D with "Is Trigger" enabled. A kinematic Rigidbody2D is
/// added automatically so trigger events fire reliably.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Projectile : MonoBehaviour
{
    [Header("Stats")]
    [SerializeField] private float speed = 6f;
    [SerializeField] private int damage = 1;

    [Tooltip("Seconds before the projectile destroys itself if it hits nothing.")]
    [SerializeField] private float lifeTime = 5f;

    [Header("Collision")]
    [Tooltip("Tag of the player object that takes damage.")]
    [SerializeField] private string playerTag = "Player";

    [Tooltip("If the projectile hits an object on these layers, it is destroyed (e.g. walls).")]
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

        // Rotate the sprite so it points the way it's traveling.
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
        if (other.CompareTag(playerTag))
        {
            if (other.TryGetComponent(out PlayerHealth health))
                health.TakeDamage(damage);

            Destroy(gameObject);
            return;
        }

        // Destroy on hitting obstacle layers (walls, etc.).
        if (((1 << other.gameObject.layer) & obstacleLayers) != 0)
            Destroy(gameObject);
    }
}
