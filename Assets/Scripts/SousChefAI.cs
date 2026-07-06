using UnityEngine;
using UnityEngine.AI;
using System.Collections;

/// <summary>
/// Simple wandering AI for sous chefs that walk around the kitchen using NavMesh.
/// Attach to a GameObject with a NavMeshAgent component.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class SousChefAI : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("Walking speed in m/s")]
    [SerializeField] private float walkSpeed = 1.5f;
    [Tooltip("How fast the agent accelerates")]
    [SerializeField] private float acceleration = 8f;
    [Tooltip("Max distance the sous chef can wander from its starting position")]
    [SerializeField] private float wanderRadius = 5f;

    [Header("Idle Behavior")]
    [Tooltip("Minimum time to wait between wanders (seconds)")]
    [SerializeField] private float minIdleTime = 1f;
    [Tooltip("Maximum time to wait between wanders (seconds)")]
    [SerializeField] private float maxIdleTime = 4f;

    [Header("Waypoints (Optional)")]
    [Tooltip("If set, the sous chef will wander between these waypoints instead of random positions")]
    [SerializeField] private Transform[] waypoints;

    [Header("Animation (Optional)")]
    [Tooltip("Optional Animator - 'Speed' float and 'IsWalking' bool will be set")]
    [SerializeField] private Animator animator;

    // ─── State ──────────────────────────────────────────
    private enum State { Idle, Walking }
    private State _state = State.Idle;

    private NavMeshAgent _agent;
    private Vector3 _startPosition;
    private float _idleTimer;
    private float _currentIdleDuration;
    private int _waypointIndex = -1;

    // ─── Public Readonly ────────────────────────────────
    public bool IsWalking => _state == State.Walking;
    public bool HasPath => _agent != null && _agent.hasPath;
    public Vector3 Destination => _agent != null ? _agent.destination : transform.position;

    // ────────────────────────────────────────────────────

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _agent.speed = walkSpeed;
        _agent.acceleration = acceleration;
        _agent.autoBraking = true;
        _agent.angularSpeed = 360f;
        _startPosition = transform.position;

        // Add interaction menu capability
        if (GetComponent<SousChefInteractable>() == null)
        {
            gameObject.AddComponent<SousChefInteractable>();
        }

        // Add GOAP components
        if (GetComponent<GoapAgent>() == null)
        {
            // Boil/Cook
            gameObject.AddComponent<Action_GetEmptyPot>();
            gameObject.AddComponent<Action_FillPot>();
            gameObject.AddComponent<Action_PlacePotOnStove>();
            gameObject.AddComponent<Action_BoilPot>();
            gameObject.AddComponent<Action_PutItemInBoilingPot>();
            gameObject.AddComponent<Action_WaitUntilCooked>();
            gameObject.AddComponent<Action_TakeCookedItemOut>();
            
            // Generic/Pick Up
            gameObject.AddComponent<Action_GetItem>();
            gameObject.AddComponent<Action_DropItem>();
            
            // Chop
            gameObject.AddComponent<Action_PlaceOnCuttingBoard>();
            gameObject.AddComponent<Action_ChopItem>();
            
            // Mix
            gameObject.AddComponent<Action_GetEmptyBowl>();
            gameObject.AddComponent<Action_PutItemInBowl>();
            gameObject.AddComponent<Action_MixBowl>();
            
            // Wash
            gameObject.AddComponent<Action_WashItem>();
            
            // Fry
            gameObject.AddComponent<Action_GetEmptyPan>();
            gameObject.AddComponent<Action_PlacePanOnStove>();
            gameObject.AddComponent<Action_HeatPan>();
            gameObject.AddComponent<Action_FryItem>();
            
            gameObject.AddComponent<GoapAgent>();
        }
    }

    private void Start()
    {
        // Verify NavMesh is available
        if (!NavMesh.SamplePosition(transform.position, out _, 1f, NavMesh.AllAreas))
        {
            Debug.LogWarning($"[SousChefAI] {gameObject.name} is not on a NavMesh! " +
                           "Make sure to bake the NavMesh (Window > AI > Navigation).", this);
        }

        // Kick off idle loop
        EnterIdle();
    }

    private void OnEnable()
    {
        // Reset state when component is re-enabled (e.g. after SousChefCarry pauses us)
        if (_agent != null && _agent.isOnNavMesh)
            EnterIdle();
    }

    private void Update()
    {
        if (_agent == null || !_agent.isOnNavMesh) return;

        switch (_state)
        {
            case State.Idle:
                UpdateIdle();
                break;
            case State.Walking:
                UpdateWalking();
                break;
        }

        UpdateAnimator();
    }

    // ─── Idle State ─────────────────────────────────────

    private void UpdateIdle()
    {
        _idleTimer += Time.deltaTime;
        if (_idleTimer >= _currentIdleDuration)
        {
            PickNewDestination();
        }
    }

    private void EnterIdle()
    {
        _state = State.Idle;
        _idleTimer = 0f;
        _currentIdleDuration = Random.Range(minIdleTime, maxIdleTime);
        _agent.isStopped = true;
    }

    // ─── Walking State ──────────────────────────────────

    private void UpdateWalking()
    {
        // Check if we've reached the destination
        if (!_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance)
        {
            if (!_agent.hasPath || _agent.velocity.sqrMagnitude < 0.01f)
            {
                EnterIdle();
            }
        }
    }

    private void EnterWalking(Vector3 destination)
    {
        _state = State.Walking;
        _agent.isStopped = false;
        _agent.SetDestination(destination);
    }

    // ─── Destination Picking ────────────────────────────

    private void PickNewDestination()
    {
        Vector3 target;

        if (waypoints != null && waypoints.Length > 0)
        {
            target = PickNextWaypoint();
        }
        else
        {
            target = PickRandomNavMeshPoint();
        }

        if (target != transform.position)
        {
            EnterWalking(target);
        }
        else
        {
            // No valid target found; stay idle and try again
            EnterIdle();
        }
    }

    private Vector3 PickNextWaypoint()
    {
        if (waypoints.Length == 1)
            return waypoints[0].position;

        // Pick a random waypoint (not the same as current if possible)
        int nextIndex;
        if (waypoints.Length == 2)
        {
            nextIndex = (_waypointIndex == 0) ? 1 : 0;
        }
        else
        {
            nextIndex = Random.Range(0, waypoints.Length);
            // Avoid picking the same waypoint twice in a row
            if (nextIndex == _waypointIndex && waypoints.Length > 1)
            {
                nextIndex = (nextIndex + 1) % waypoints.Length;
            }
        }

        _waypointIndex = nextIndex;
        return waypoints[nextIndex].position;
    }

    private Vector3 PickRandomNavMeshPoint()
    {
        var center = _startPosition;
        for (var i = 0; i < 30; i++) // Try up to 30 times to find a valid point
        {
            var randomDirection = Random.insideUnitSphere * wanderRadius;
            randomDirection += center;
            randomDirection.y = center.y; // Keep on same vertical plane

            if (NavMesh.SamplePosition(randomDirection, out var hit, wanderRadius * 0.5f, NavMesh.AllAreas))
            {
                return hit.position;
            }
        }

        // Fallback: stay put
        Debug.LogWarning($"[SousChefAI] {gameObject.name} couldn't find a valid wander point.", this);
        return transform.position;
    }

    // ─── Animation ──────────────────────────────────────

    private void UpdateAnimator()
    {
        if (animator == null) return;

        var speed = _agent.velocity.magnitude;
        animator.SetFloat("Speed", speed);
        animator.SetBool("IsWalking", _state == State.Walking && speed > 0.1f);
    }

    // ─── Public API ─────────────────────────────────────

    /// <summary>Make the sous chef walk to a specific point (overrides current behavior).</summary>
    public void GoTo(Vector3 destination)
    {
        if (_agent == null || !_agent.isOnNavMesh) return;
        EnterWalking(destination);
    }

    /// <summary>Make the sous chef stop and idle immediately.</summary>
    public void StopAndIdle()
    {
        EnterIdle();
    }

    /// <summary>Set new walk speed at runtime.</summary>
    public void SetWalkSpeed(float speed)
    {
        walkSpeed = speed;
        if (_agent != null)
            _agent.speed = speed;
    }

    // ─── Debug Visualization ────────────────────────────

    private void OnDrawGizmosSelected()
    {
        // Draw wander radius
        Gizmos.color = new Color(0.2f, 0.8f, 0.2f, 0.3f);
        var center = Application.isPlaying && _agent != null ? _startPosition : transform.position;
        Gizmos.DrawWireSphere(center, wanderRadius);

        // Draw waypoint connections if set
        if (waypoints != null && waypoints.Length > 0)
        {
            Gizmos.color = Color.yellow;
            for (var i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] != null)
                {
                    Gizmos.DrawSphere(waypoints[i].position, 0.15f);
                    if (i < waypoints.Length - 1 && waypoints[i + 1] != null)
                        Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
                }
            }
        }

        // Draw current destination
        if (Application.isPlaying && _agent != null && _agent.hasPath)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(_agent.destination, 0.2f);
        }
    }
}
