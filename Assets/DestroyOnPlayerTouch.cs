using UnityEngine;

/// <summary>
/// Destroys this GameObject when the player touches it. Attach to the Enemy.
/// Works whether the enemy's Collider2D is a solid collider or a trigger.
/// Requires a Collider2D on this object and a Rigidbody2D on either object
/// (the Player already has one).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class DestroyOnPlayerTouch : MonoBehaviour
{
    [Tooltip("Tag of the object that makes this disappear on contact.")]
    [SerializeField] private string playerTag = "Player";

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryDisappear(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryDisappear(other);
    }

    private void TryDisappear(Collider2D other)
    {
        if (other.CompareTag(playerTag))
            Destroy(gameObject);
    }
}
