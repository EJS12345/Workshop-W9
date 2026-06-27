using UnityEngine;

/// <summary>
/// 2D enemy "brain" with four states:
///   Patrol  - walks a loop of waypoints, pausing at each.
///   Chase   - if it can SEE the Player (in radius, inside the FOV cone, no wall blocking),
///             move toward them.
///   Attack  - within attackRange, stop and log once a second.
///   Search  - lost sight of the Player: go to their last-known position, look around a
///             moment, then give up and return to Patrol.
///
/// Stretch goals applied: Line of sight (raycast), Search (last-known position),
/// Smooth turn (lerp rotation toward movement), Alert (flash on first spotting).
/// </summary>
public class EnemyController : MonoBehaviour
{
    private enum State { Patrol, Chase, Attack, Search }

    [Header("Patrol")]
    [Tooltip("Waypoints to patrol between, in order. Drag empty GameObjects here.")]
    [SerializeField] private Transform[] waypoints;

    [Tooltip("Movement speed (units per second) for patrol and chase.")]
    [SerializeField] private float moveSpeed = 2.5f;

    [Tooltip("How close (units) counts as 'reached' a waypoint.")]
    [SerializeField] private float waypointTolerance = 0.05f;

    [Tooltip("Seconds to pause at each waypoint.")]
    [SerializeField] private float waitTime = 1f;

    [Header("Detection")]
    [Tooltip("Tag of the object this enemy hunts.")]
    [SerializeField] private string playerTag = "Player";

    [Tooltip("How far the enemy can sense the player.")]
    [SerializeField] private float detectionRadius = 5f;

    [Tooltip("Total field-of-view angle (degrees) in front of the enemy.")]
    [SerializeField] private float fieldOfViewAngle = 90f;

    [Header("Line of sight")]
    [Tooltip("Layers that block vision (e.g. walls). If the player is behind these, the enemy can't see them.")]
    [SerializeField] private LayerMask obstacleMask;

    [Header("Attack")]
    [Tooltip("Distance at which the enemy stops and attacks.")]
    [SerializeField] private float attackRange = 1.25f;

    [Tooltip("Seconds between attack logs.")]
    [SerializeField] private float attackInterval = 1f;

    [Header("Search")]
    [Tooltip("Seconds to keep looking at the last-known position before giving up.")]
    [SerializeField] private float searchDuration = 2.5f;

    [Header("Smooth turn")]
    [Tooltip("If true, the body rotates smoothly to face its movement direction.")]
    [SerializeField] private bool smoothTurn = true;

    [Tooltip("Turn speed in degrees per second.")]
    [SerializeField] private float turnSpeed = 540f;

    [Header("Alert (flash on spotting the player)")]
    [Tooltip("Sprite to flash when the enemy first spots the player. Auto-found if left empty.")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [SerializeField] private Color alertColor = Color.red;

    [Tooltip("How long the alert flash lasts (seconds).")]
    [SerializeField] private float alertFlashDuration = 0.3f;

    private State _state = State.Patrol;
    private Transform _player;
    private int _currentWaypoint;
    private float _waitTimer;
    private float _attackTimer;

    private Vector2 _lastKnownPosition;
    private float _searchTimer;

    private Color _originalColor = Color.white;
    private float _alertFlashUntil;

    // The direction the enemy is "looking". Used for the field-of-view test.
    private Vector2 _facing = Vector2.right;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
            _originalColor = spriteRenderer.color;
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObj != null)
            _player = playerObj.transform;
    }

    /// <summary>
    /// Assigns patrol waypoints at runtime (used by spawners, since prefabs can't
    /// reference scene objects). Resets patrol to the first waypoint.
    /// </summary>
    public void SetWaypoints(Transform[] points)
    {
        waypoints = points;
        _currentWaypoint = 0;
        _waitTimer = 0f;
    }

    /// <summary>Override movement speed (used by spawners to give a squad varied speeds).</summary>
    public void SetMoveSpeed(float speed)
    {
        moveSpeed = speed;
    }

    private void Update()
    {
        // Re-acquire the player if it spawned after this enemy.
        if (_player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
            if (playerObj != null)
                _player = playerObj.transform;
        }

        switch (_state)
        {
            case State.Patrol:
                Patrol();
                if (CanSeePlayer())
                    EnterChase();
                break;

            case State.Chase:
                Chase();
                break;

            case State.Attack:
                Attack();
                break;

            case State.Search:
                Search();
                break;
        }

        UpdateAlertFlash();
        ApplySmoothTurn();
    }

    private void Patrol()
    {
        if (waypoints == null || waypoints.Length == 0)
            return;

        // Pausing at a waypoint.
        if (_waitTimer > 0f)
        {
            _waitTimer -= Time.deltaTime;
            return;
        }

        Transform target = waypoints[_currentWaypoint];
        if (target == null)
            return;

        MoveTowards(target.position);

        if (Vector2.Distance(transform.position, target.position) <= waypointTolerance)
        {
            _waitTimer = waitTime;
            _currentWaypoint = (_currentWaypoint + 1) % waypoints.Length;
        }
    }

    private void Chase()
    {
        if (_player == null)
        {
            _state = State.Patrol;
            return;
        }

        // Keep chasing only while the player is actually visible.
        if (CanSeePlayer())
        {
            _lastKnownPosition = _player.position;

            float distance = Vector2.Distance(transform.position, _player.position);
            if (distance <= attackRange)
            {
                _state = State.Attack;
                _attackTimer = 0f;
                return;
            }

            MoveTowards(_player.position);
        }
        else
        {
            // Lost sight -> investigate the last spot we saw them.
            EnterSearch();
        }
    }

    private void Attack()
    {
        if (_player == null)
        {
            _state = State.Patrol;
            return;
        }

        if (!CanSeePlayer())
        {
            EnterSearch();
            return;
        }

        _lastKnownPosition = _player.position;
        float distance = Vector2.Distance(transform.position, _player.position);

        // Player stepped just out of attack range but is still visible -> chase again.
        if (distance > attackRange)
        {
            _state = State.Chase;
            return;
        }

        // Face the player while attacking (no movement).
        _facing = ((Vector2)(_player.position - transform.position)).normalized;

        _attackTimer -= Time.deltaTime;
        if (_attackTimer <= 0f)
        {
            Debug.Log($"{name} attacks the player!", this);
            _attackTimer = attackInterval;
        }
    }

    private void Search()
    {
        // Spotted the player again mid-search -> resume the chase.
        if (CanSeePlayer())
        {
            EnterChase();
            return;
        }

        // Walk to where we last saw them.
        if (Vector2.Distance(transform.position, _lastKnownPosition) > waypointTolerance)
        {
            MoveTowards(_lastKnownPosition);
        }
        else
        {
            // Arrived: look around for a moment, then give up.
            _searchTimer -= Time.deltaTime;
            if (_searchTimer <= 0f)
                _state = State.Patrol;
        }
    }

    private void EnterChase()
    {
        bool wasAlreadyAware = _state == State.Chase || _state == State.Attack;
        _state = State.Chase;

        if (!wasAlreadyAware)
            TriggerAlert();
    }

    private void EnterSearch()
    {
        _state = State.Search;
        _searchTimer = searchDuration;
    }

    private void TriggerAlert()
    {
        Debug.Log($"{name} spotted the player!", this);
        _alertFlashUntil = Time.time + alertFlashDuration;
    }

    private void UpdateAlertFlash()
    {
        if (spriteRenderer == null)
            return;

        spriteRenderer.color = Time.time < _alertFlashUntil ? alertColor : _originalColor;
    }

    private void ApplySmoothTurn()
    {
        if (!smoothTurn || _facing.sqrMagnitude < 0.0001f)
            return;

        float targetAngle = Mathf.Atan2(_facing.y, _facing.x) * Mathf.Rad2Deg;
        float currentAngle = transform.eulerAngles.z;
        float newAngle = Mathf.MoveTowardsAngle(currentAngle, targetAngle, turnSpeed * Time.deltaTime);
        transform.rotation = Quaternion.Euler(0f, 0f, newAngle);
    }

    private void MoveTowards(Vector3 destination)
    {
        Vector3 next = Vector3.MoveTowards(transform.position, destination, moveSpeed * Time.deltaTime);

        Vector2 delta = (Vector2)(next - transform.position);
        if (delta.sqrMagnitude > 0.0000001f)
            _facing = delta.normalized;

        transform.position = next;
    }

    private bool CanSeePlayer()
    {
        if (_player == null)
            return false;

        Vector2 toPlayer = (Vector2)(_player.position - transform.position);
        float distance = toPlayer.magnitude;

        if (distance > detectionRadius)
            return false;

        // Must be inside the frontal FOV cone.
        float angleToPlayer = Vector2.Angle(_facing, toPlayer);
        if (angleToPlayer > fieldOfViewAngle * 0.5f)
            return false;

        // Line of sight: a wall between us blocks vision.
        if (obstacleMask.value != 0)
        {
            RaycastHit2D hit = Physics2D.Raycast(transform.position, toPlayer.normalized, distance, obstacleMask);
            if (hit.collider != null)
                return false;
        }

        return true;
    }

    private void OnDrawGizmosSelected()
    {
        // Detection radius (yellow).
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        // Attack range (red).
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        // Field-of-view cone (cyan), based on current facing.
        Vector3 facing3 = new Vector3(_facing.x, _facing.y, 0f);
        if (facing3 == Vector3.zero)
            facing3 = Vector3.right;

        Quaternion left = Quaternion.Euler(0f, 0f, fieldOfViewAngle * 0.5f);
        Quaternion right = Quaternion.Euler(0f, 0f, -fieldOfViewAngle * 0.5f);

        Vector3 leftEdge = left * facing3 * detectionRadius;
        Vector3 rightEdge = right * facing3 * detectionRadius;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, transform.position + leftEdge);
        Gizmos.DrawLine(transform.position, transform.position + rightEdge);

        // Last-known position while searching (white).
        if (Application.isPlaying && _state == State.Search)
        {
            Gizmos.color = Color.white;
            Gizmos.DrawWireSphere(_lastKnownPosition, 0.25f);
            Gizmos.DrawLine(transform.position, _lastKnownPosition);
        }
    }
}
