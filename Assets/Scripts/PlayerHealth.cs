using System;
using UnityEngine;

/// <summary>
/// Simple health for the player. Takes damage from projectiles and respawns at a
/// spawn point when health runs out. Attach to the same GameObject as Player.cs.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 3;

    [Tooltip("Seconds of invincibility after taking a hit (prevents instant multi-hits).")]
    [SerializeField] private float invincibilityTime = 0.75f;

    [Header("Respawn")]
    [Tooltip("Where the player reappears after dying. If empty, uses the start position.")]
    [SerializeField] private Transform respawnPoint;

    private int _currentHealth;
    private float _invincibleUntil;
    private Vector3 _startPosition;

    /// <summary>Fired whenever health changes: (currentHealth, maxHealth).</summary>
    public event Action<int, int> OnHealthChanged;

    /// <summary>Fired when health reaches zero (just before respawn).</summary>
    public event Action OnDied;

    public int CurrentHealth => _currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsInvincible => Time.time < _invincibleUntil;

    private void Awake()
    {
        _startPosition = transform.position;
        _currentHealth = maxHealth;
    }

    private void Start()
    {
        OnHealthChanged?.Invoke(_currentHealth, maxHealth);
    }

    public void TakeDamage(int amount)
    {
        if (IsInvincible || _currentHealth <= 0)
            return;

        _currentHealth = Mathf.Max(0, _currentHealth - amount);
        _invincibleUntil = Time.time + invincibilityTime;
        OnHealthChanged?.Invoke(_currentHealth, maxHealth);

        if (_currentHealth <= 0)
            Die();
    }

    private void Die()
    {
        OnDied?.Invoke();
        Respawn();
    }

    public void Respawn()
    {
        transform.position = respawnPoint != null ? respawnPoint.position : _startPosition;

        // Stop any residual motion from the Rigidbody2D.
        if (TryGetComponent(out Rigidbody2D rb))
            rb.linearVelocity = Vector2.zero;

        _currentHealth = maxHealth;
        _invincibleUntil = Time.time + invincibilityTime;
        OnHealthChanged?.Invoke(_currentHealth, maxHealth);
    }
}
