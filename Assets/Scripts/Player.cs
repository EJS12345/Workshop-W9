using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Top-down 2D player movement using the new Input System (direct keyboard polling,
/// no Input Action asset required). Attach to a GameObject that has a Rigidbody2D.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Player : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("Movement speed in units per second.")]
    [SerializeField] private float moveSpeed = 5f;

    [Tooltip("How quickly the player accelerates/decelerates. Higher = snappier.")]
    [SerializeField] private float acceleration = 50f;

    [Header("Visuals (optional)")]
    [Tooltip("Sprite to flip horizontally based on facing direction. Leave empty to ignore.")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Tooltip("Animator with a 'Speed' float and optional 'MoveX'/'MoveY' floats. Leave empty to ignore.")]
    [SerializeField] private Animator animator;

    private Rigidbody2D _rb;
    private Vector2 _moveInput;
    private Vector2 _currentVelocity;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();

        // Top-down: no gravity pulling the player down.
        _rb.gravityScale = 0f;
        _rb.freezeRotation = true;

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        ReadInput();
        UpdateVisuals();
    }

    private void FixedUpdate()
    {
        // Smoothly move the current velocity toward the desired velocity.
        Vector2 targetVelocity = _moveInput * moveSpeed;
        _currentVelocity = Vector2.MoveTowards(
            _currentVelocity,
            targetVelocity,
            acceleration * Time.fixedDeltaTime);

        _rb.linearVelocity = _currentVelocity;
    }

    private void ReadInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            _moveInput = Vector2.zero;
            return;
        }

        float x = 0f;
        float y = 0f;

        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) x -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) x += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) y -= 1f;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) y += 1f;

        // Normalize so diagonal movement isn't faster than straight movement.
        _moveInput = new Vector2(x, y).normalized;
    }

    private void UpdateVisuals()
    {
        if (spriteRenderer != null && Mathf.Abs(_moveInput.x) > 0.01f)
            spriteRenderer.flipX = _moveInput.x < 0f;

        if (animator != null)
        {
            animator.SetFloat("Speed", _moveInput.sqrMagnitude);
            animator.SetFloat("MoveX", _moveInput.x);
            animator.SetFloat("MoveY", _moveInput.y);
        }
    }

    /// <summary>Current facing/movement direction (zero when idle). Handy for other systems.</summary>
    public Vector2 MoveInput => _moveInput;
}
