using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Carry behaviour for sous chefs. Supports both autonomous scanning
/// and commanded GoFetch(item, deliverTo) from a SousChefCommander.
/// Pauses SousChefAI while navigating to a target.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class SousChefCarry : MonoBehaviour
{
    [Header("Pickup")]
    [Tooltip("How close to get before picking up an item")]
    [SerializeField] private float pickupRange = 1.5f;
    [Tooltip("Transform where carried items are held (child of this GameObject)")]
    public Transform carryPoint;

    [Header("Delivery")]
    [Tooltip("How close to get to the delivery target before dropping")]
    public float deliverRange = 1.5f;
    [Tooltip("Time to pause after dropping before going idle")]
    [SerializeField] private float cooldownAfterDrop = 1f;

    [Header("Autonomous (optional)")]
    [Tooltip("If true, the sous chef will autonomously look for items to fetch")]
    [SerializeField] private bool autonomousMode = false;
    [Tooltip("How far to scan for items (autonomous mode only)")]
    [SerializeField] private float seekRange = 8f;
    [Tooltip("How often to scan (autonomous mode only)")]
    [SerializeField] private float scanInterval = 3f;
    [Tooltip("Where to deliver items in autonomous mode. Null = random spot.")]
    [SerializeField] private Transform dropSpot;

    // ─── State ──────────────────────────────────────────
    private enum CarryState { Idle, MovingToItem, CarryingToDrop, Dropping }
    private CarryState _state = CarryState.Idle;

    private NavMeshAgent _agent;
    private SousChefAI _wanderAI;
    private Carriable _heldItem;
    private Carriable _targetItem;
    private Transform _deliverTo;
    private float _scanTimer;
    private float _cooldownTimer;
    private bool _isFetchCommand;

    // ─── Public ─────────────────────────────────────────
    public bool IsCarrying => _heldItem != null;
    public bool IsBusy => _state != CarryState.Idle;
    public Carriable HeldItem => _heldItem;

    // ────────────────────────────────────────────────────

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _wanderAI = GetComponent<SousChefAI>();
    }

    private void Start()
    {
        if (carryPoint == null)
            Debug.LogWarning($"[SousChefCarry] No carryPoint assigned on {gameObject.name}!", this);

        // Disable wandering by default — wait for commands
        if (_wanderAI != null)
            _wanderAI.enabled = false;
    }

    private void Update()
    {
        if (_agent == null || !_agent.isOnNavMesh) return;

        switch (_state)
        {
            case CarryState.Idle:
                UpdateIdle();
                break;
            case CarryState.MovingToItem:
                UpdateMovingToItem();
                break;
            case CarryState.CarryingToDrop:
                UpdateCarryingToDrop();
                break;
            case CarryState.Dropping:
                UpdateDropping();
                break;
        }
    }

    // ─── Idle (autonomous scan, if enabled) ─────────────

    private void UpdateIdle()
    {
        if (!autonomousMode) return;

        _scanTimer += Time.deltaTime;
        if (_scanTimer >= scanInterval)
        {
            _scanTimer = 0f;
            TryFindItem();
        }
    }

    private void EnterIdle()
    {
        _state = CarryState.Idle;
        _scanTimer = 0f;
        _isFetchCommand = false;
        _deliverTo = null;
        // Don't resume wandering — we keep it off for now
    }

    // ─── Public: GoFetch command ────────────────────────

    /// <summary>
    /// Command this sous chef to walk to an item, pick it up,
    /// and deliver it to the specified transform.
    /// </summary>
    /// <returns>True if the command was accepted.</returns>
    public bool GoFetch(Carriable item, Transform deliverTo)
    {
        if (IsBusy || item == null || item.IsBeingCarried)
            return false;

        _targetItem = item;
        _deliverTo = deliverTo;
        _isFetchCommand = true;

        EnterMovingToItem();
        return true;
    }

    // ─── Moving to item ─────────────────────────────────

    private void EnterMovingToItem()
    {
        _state = CarryState.MovingToItem;
        PauseWandering();
        _agent.isStopped = false;
        _agent.SetDestination(_targetItem.transform.position);
    }

    private void UpdateMovingToItem()
    {
        if (_targetItem == null || _targetItem.IsBeingCarried)
        {
            _targetItem = null;
            EnterIdle();
            return;
        }

        _agent.SetDestination(_targetItem.transform.position);

        var dist = Vector3.Distance(transform.position, _targetItem.transform.position);
        if (dist <= pickupRange)
        {
            DoPickup();
        }
    }

    private void DoPickup()
    {
        if (_targetItem == null || carryPoint == null) return;

        _targetItem.Pickup(carryPoint);
        _heldItem = _targetItem;
        _targetItem = null;

        Debug.Log($"[SousChefCarry] {gameObject.name} picked up {_heldItem.name}");

        EnterCarryingToDrop();
    }

    public void ForcePickup(GameObject obj)
    {
        var item = obj.GetComponent<Carriable>();
        if (item != null && carryPoint != null)
        {
            item.Pickup(carryPoint);
            _heldItem = item;
            _targetItem = null;
        }
    }

    public void ForceDrop()
    {
        if (_heldItem != null)
        {
            _heldItem.Drop();
            _heldItem = null;
        }
    }

    // ─── Carrying to drop ───────────────────────────────

    private void EnterCarryingToDrop()
    {
        _state = CarryState.CarryingToDrop;

        Vector3 destination;
        if (_isFetchCommand && _deliverTo != null)
        {
            // Deliver near the commander (player)
            destination = _deliverTo.position;
        }
        else if (dropSpot != null)
        {
            destination = dropSpot.position;
        }
        else
        {
            destination = PickRandomNavMeshPoint();
        }

        _agent.isStopped = false;
        _agent.SetDestination(destination);
    }

    private void UpdateCarryingToDrop()
    {
        if (_heldItem == null)
        {
            EnterIdle();
            return;
        }

        // Update destination if delivering to a moving target (player)
        if (_isFetchCommand && _deliverTo != null)
        {
            _agent.SetDestination(_deliverTo.position);
        }

        // Check arrival: close enough to deliver target
        var targetPos = _isFetchCommand && _deliverTo != null
            ? _deliverTo.position
            : _agent.destination;

        var dist = Vector3.Distance(transform.position, targetPos);
        if (dist <= deliverRange && !_agent.pathPending)
        {
            if (_agent.remainingDistance <= deliverRange || _agent.velocity.sqrMagnitude < 0.01f)
            {
                EnterDropping();
            }
        }
    }

    // ─── Dropping ───────────────────────────────────────

    private void EnterDropping()
    {
        _state = CarryState.Dropping;
        _cooldownTimer = 0f;
        _agent.isStopped = true;

        if (_heldItem != null)
        {
            _heldItem.Drop();
            Debug.Log($"[SousChefCarry] {gameObject.name} dropped {_heldItem.name}");
            _heldItem = null;
        }
    }

    private void UpdateDropping()
    {
        _cooldownTimer += Time.deltaTime;
        if (_cooldownTimer >= cooldownAfterDrop)
        {
            EnterIdle();
        }
    }

    // ─── Wandering control ──────────────────────────────

    private void PauseWandering()
    {
        if (_wanderAI != null)
            _wanderAI.enabled = false;
    }

    // ─── Helpers ────────────────────────────────────────

    private void TryFindItem()
    {
        var hits = Physics.OverlapSphere(transform.position, seekRange);
        float closestDist = float.MaxValue;
        Carriable closest = null;

        foreach (var hit in hits)
        {
            var carriable = hit.GetComponentInParent<Carriable>();
            if (carriable == null || carriable.IsBeingCarried) continue;

            var dist = Vector3.Distance(transform.position, carriable.transform.position);
            if (dist < closestDist)
            {
                closestDist = dist;
                closest = carriable;
            }
        }

        if (closest != null)
        {
            _targetItem = closest;
            _isFetchCommand = false;
            EnterMovingToItem();
        }
    }

    private Vector3 PickRandomNavMeshPoint()
    {
        var center = transform.position;
        for (var i = 0; i < 20; i++)
        {
            var dir = Random.insideUnitSphere * 4f;
            dir.y = 0;
            var point = center + dir;
            if (NavMesh.SamplePosition(point, out var hit, 3f, NavMesh.AllAreas))
                return hit.position;
        }
        return center;
    }

    // ─── Editor ─────────────────────────────────────────

    private void OnDrawGizmosSelected()
    {
        if (carryPoint != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(carryPoint.position, 0.1f);
        }

        if (_targetItem != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, _targetItem.transform.position);
        }
    }
}
