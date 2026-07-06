using UnityEngine;

/// <summary>
/// Attach to any GameObject with a Rigidbody to make it carriable.
/// Uses Rigidbody.MovePosition/MoveRotation for smooth physics-aware following.
/// Fully reusable — any carrier (player, NPC) can call Pickup()/Drop().
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Carriable : MonoBehaviour
{
    [Header("Carry Settings")]
    [Tooltip("Forward velocity applied when dropped (for throwing)")]
    public float throwForce = 3f;

    public bool IsBeingCarried { get; private set; }
    public bool IsContained { get; private set; }

    private Transform _carryTarget;
    private Rigidbody _rb;
    private Collider[] _colliders;
    private Collider[] _carrierColliders;
    private bool[] _colliderTriggerStates;
    private bool[] _containedColliderTriggerStates;

    // Saved original rigidbody state
    private bool _wasKinematic;
    private bool _wasUsingGravity;
    private RigidbodyConstraints _originalConstraints;
    private RigidbodyInterpolation _originalInterpolation;
    private bool _containedWasKinematic;
    private bool _containedWasUsingGravity;
    private RigidbodyConstraints _containedOriginalConstraints;
    private RigidbodyInterpolation _containedOriginalInterpolation;
    private Transform _containedOriginalParent;
    private Vector3 _containedOriginalScale;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        RefreshColliders();
    }

    /// <summary>
    /// Called by a carrier to pick up this object.
    /// </summary>
    public void Pickup(Transform carryPoint)
    {
        if (IsBeingCarried) return;

        if (carryPoint == null)
        {
            Debug.LogError($"[Carriable] Pickup called with null carryPoint on {name}!");
            return;
        }

        RefreshColliders();

        if (IsContained)
            RestoreContainedStateForPickup();

        _carrierColliders = carryPoint.root.GetComponentsInChildren<Collider>();

        // Save original state
        _wasKinematic = _rb.isKinematic;
        _wasUsingGravity = _rb.useGravity;
        _originalConstraints = _rb.constraints;
        _originalInterpolation = _rb.interpolation;
        _colliderTriggerStates = new bool[_colliders.Length];

        // Kill all physics movement
        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;

        // Configure for carrying — kinematic means no gravity/forces affect it
        _rb.isKinematic = true;
        _rb.useGravity = false;
        _rb.interpolation = RigidbodyInterpolation.None;

        // Make colliders triggers to avoid pushing the player
        for (int i = 0; i < _colliders.Length; i++)
        {
            var col = _colliders[i];
            if (col == null) continue;
            _colliderTriggerStates[i] = col.isTrigger;
            col.isTrigger = true;
        }
        SetCarrierCollisionIgnored(true);

        _carryTarget = carryPoint;
        IsBeingCarried = true;

        // Snap to carry point immediately
        transform.SetPositionAndRotation(carryPoint.position, carryPoint.rotation);
        Debug.Log($"[Carriable] {name} picked up. CarryTarget world pos: {carryPoint.position}, obj pos: {transform.position}");
    }

    /// <summary>
    /// Called by a carrier to drop this object.
    /// </summary>
    /// <param name="throwVelocity">Optional initial velocity (e.g. forward throw when dropping).</param>
    public void Drop(Vector3? throwVelocity = null)
    {
        if (!IsBeingCarried) return;

        // Restore original state
        _rb.isKinematic = _wasKinematic;
        _rb.useGravity = _wasUsingGravity;
        _rb.constraints = _originalConstraints;
        _rb.interpolation = _originalInterpolation;

        // Restore colliders
        for (int i = 0; i < _colliders.Length; i++)
        {
            var col = _colliders[i];
            if (col == null) continue;
            col.isTrigger = _colliderTriggerStates != null && i < _colliderTriggerStates.Length
                ? _colliderTriggerStates[i]
                : false;
        }

        // Apply throw velocity if provided
        if (throwVelocity.HasValue)
        {
            _rb.linearVelocity = throwVelocity.Value;
        }

        _carryTarget = null;
        IsBeingCarried = false;
        StartCoroutine(RestoreCarrierCollisionAfterDelay());
    }

    public void PlaceInContainer(Transform container, Vector3 localPosition, Quaternion localRotation, Vector3 localScale)
    {
        if (container == null) return;

        RefreshColliders();

        if (!IsContained)
        {
            _containedOriginalParent = transform.parent;
            _containedOriginalScale = transform.localScale;
            _containedWasKinematic = IsBeingCarried ? _wasKinematic : _rb.isKinematic;
            _containedWasUsingGravity = IsBeingCarried ? _wasUsingGravity : _rb.useGravity;
            _containedOriginalConstraints = IsBeingCarried ? _originalConstraints : _rb.constraints;
            _containedOriginalInterpolation = IsBeingCarried ? _originalInterpolation : _rb.interpolation;
            _containedColliderTriggerStates = new bool[_colliders.Length];

            for (int i = 0; i < _colliders.Length; i++)
            {
                var col = _colliders[i];
                if (col == null) continue;
                _containedColliderTriggerStates[i] = _colliderTriggerStates != null && i < _colliderTriggerStates.Length
                    ? _colliderTriggerStates[i]
                    : col.isTrigger;
            }
        }

        if (IsBeingCarried)
        {
            _carryTarget = null;
            IsBeingCarried = false;
            SetCarrierCollisionIgnored(false);
            _carrierColliders = null;
        }

        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        _rb.isKinematic = true;
        _rb.useGravity = false;
        _rb.interpolation = RigidbodyInterpolation.None;

        for (int i = 0; i < _colliders.Length; i++)
        {
            var col = _colliders[i];
            if (col == null) continue;
            col.isTrigger = true;
        }

        transform.SetParent(container, false);
        transform.localPosition = localPosition;
        transform.localRotation = localRotation;
        transform.localScale = localScale;
        IsContained = true;
    }

    private void LateUpdate()
    {
        if (!IsBeingCarried || _carryTarget == null) return;

        // Kinematic rigidbody — set transform directly each frame for frame-rate-smooth following
        // LateUpdate ensures the carry target has already been positioned by the player controller
        transform.SetPositionAndRotation(_carryTarget.position, _carryTarget.rotation);
    }

    private void RefreshColliders()
    {
        _colliders = GetComponentsInChildren<Collider>();
    }

    private void RestoreContainedStateForPickup()
    {
        transform.SetParent(_containedOriginalParent);
        transform.localScale = _containedOriginalScale;

        _rb.isKinematic = _containedWasKinematic;
        _rb.useGravity = _containedWasUsingGravity;
        _rb.constraints = _containedOriginalConstraints;
        _rb.interpolation = _containedOriginalInterpolation;

        for (int i = 0; i < _colliders.Length; i++)
        {
            var col = _colliders[i];
            if (col == null) continue;
            col.isTrigger = _containedColliderTriggerStates != null && i < _containedColliderTriggerStates.Length
                ? _containedColliderTriggerStates[i]
                : false;
        }

        IsContained = false;
        _containedColliderTriggerStates = null;
    }

    private void SetCarrierCollisionIgnored(bool ignored)
    {
        if (_colliders == null || _carrierColliders == null) return;

        foreach (var itemCollider in _colliders)
        {
            if (itemCollider == null) continue;

            foreach (var carrierCollider in _carrierColliders)
            {
                if (carrierCollider == null || carrierCollider == itemCollider) continue;
                Physics.IgnoreCollision(itemCollider, carrierCollider, ignored);
            }
        }
    }

    private System.Collections.IEnumerator RestoreCarrierCollisionAfterDelay()
    {
        yield return new WaitForSeconds(0.25f);

        if (!IsBeingCarried)
        {
            SetCarrierCollisionIgnored(false);
            _carrierColliders = null;
        }
    }
}
