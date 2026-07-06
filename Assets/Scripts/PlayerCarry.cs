using UnityEngine;

/// <summary>
/// Handles picking up and dropping Carriable objects via raycast.
/// Attach to the PlayerCapsule. Requires a CarryPoint child transform
/// and a reference to StarterAssetsInputs on the same GameObject.
/// </summary>
public class PlayerCarry : MonoBehaviour
{
    [Header("Carry Setup")]
    [Tooltip("Transform where carried objects are held (child of PlayerCameraRoot or player)")]
    public Transform carryPoint;
    [Tooltip("How far the player can reach to pick up objects")]
    public float carryDistance = 2.5f;
    [Tooltip("Which layers can be picked up")]
    public LayerMask carriableLayers = -1; // Everything by default
    [Tooltip("Minimum time between interact attempts")]
    public float interactCooldown = 0.3f;

    [Header("Interaction Circle")]
    [SerializeField] private Color pickupCircleColor = new(0.35f, 0.9f, 1f, 0.95f);
    [SerializeField] private Color placeCircleColor = new(0.25f, 1f, 0.55f, 0.95f);
    [SerializeField] private Color toggleCircleColor = new(1f, 0.78f, 0.24f, 0.95f);

    private Camera _camera;
    private StarterAssets.StarterAssetsInputs _input;
    private InteractionCircleRenderer _interactionCircle;
    private Carriable _heldItem;
    private float _lastInteractTime;

    /// <summary>VoiceObject on the currently held item, or null.</summary>
    public VoiceObject HeldVoiceObject => _heldItem != null ? _heldItem.GetComponent<VoiceObject>() : null;
    public Carriable HeldItem => _heldItem;

    private bool _wasInteractPressed;

    private void Start()
    {
        _camera = Camera.main;
        _input = GetComponent<StarterAssets.StarterAssetsInputs>();
        _interactionCircle = GetComponent<InteractionCircleRenderer>();
        if (_interactionCircle == null)
        {
            _interactionCircle = gameObject.AddComponent<InteractionCircleRenderer>();
        }

        if (_camera == null)
            Debug.LogError("[PlayerCarry] No main camera found!");
        if (_input == null)
            Debug.LogError("[PlayerCarry] No StarterAssetsInputs found on " + gameObject.name);
        if (carryPoint == null)
            Debug.LogError("[PlayerCarry] No carryPoint assigned! Create a child Transform for the carry position.");
    }

    private RadialMenuOption[] _currentDisplayedOptions;

    private bool OptionsHaveSameNames(RadialMenuOption[] a, RadialMenuOption[] b)
    {
        if (a == null && b == null) return true;
        if (a == null || b == null) return false;
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++)
        {
            if (a[i].DisplayName != b[i].DisplayName) return false;
        }
        return true;
    }

    private void Update()
    {
        UpdateInteractionCircle();

        if (_input == null) return;

        var playerInput = GetComponent<UnityEngine.InputSystem.PlayerInput>();
        if (playerInput == null) return;

        var interactAction = playerInput.actions["Interact"];
        if (interactAction == null) return;

        bool interactPressed = interactAction.IsPressed();

        var options = GetInteractionOptions();
        if (options != null && options.Length > 0)
        {
            if (InteractionMenuController.Instance == null)
            {
                var go = new GameObject("InteractionMenuManager");
                go.AddComponent<InteractionMenuController>();
            }

            if (!OptionsHaveSameNames(_currentDisplayedOptions, options) || !InteractionMenuController.Instance.IsOpen)
            {
                InteractionMenuController.Instance.OpenMenu(options);
            }
            else
            {
                InteractionMenuController.Instance.SilentUpdateOptions(options);
            }
            _currentDisplayedOptions = options;
        }
        else
        {
            if (_currentDisplayedOptions != null && _currentDisplayedOptions.Length > 0)
            {
                if (InteractionMenuController.Instance != null)
                {
                    InteractionMenuController.Instance.CloseMenu();
                }
                _currentDisplayedOptions = null;
            }
        }

        if (interactPressed && !_wasInteractPressed && Time.time - _lastInteractTime >= interactCooldown)
        {
            _lastInteractTime = Time.time;
            
            if (InteractionMenuController.Instance != null && InteractionMenuController.Instance.IsOpen)
            {
                InteractionMenuController.Instance.SelectCurrent();
            }
            else if (_heldItem != null)
            {
                DoDrop();
            }
        }

        _wasInteractPressed = interactPressed;
    }

    private RadialMenuOption[] GetInteractionOptions()
    {
        var optionsList = new System.Collections.Generic.List<RadialMenuOption>();

        if (_heldItem != null)
        {
            if (_camera != null)
            {
                var hits = GetSortedInteractionHits();
                if (hits.Length > 0)
                {
                    string hitNames = "PlayerCarry HITS (holding item): ";
                    foreach (var h in hits) hitNames += h.collider.gameObject.name + ", ";
                    Debug.Log(hitNames);

                    foreach (var h in hits)
                    {
                        var interactables = h.collider.GetComponentsInParent<IInteractableRadial>();
                        if (interactables != null && interactables.Length > 0)
                        {
                            foreach (var interactable in interactables)
                            {
                                var opts = interactable.GetInteractionOptions(gameObject);
                                if (opts != null) optionsList.AddRange(opts);
                            }
                            if (optionsList.Count > 0) break;
                        }
                    }

                    var dial = hits[0].collider.GetComponentInParent<StoveDial>();
                    if (dial != null)
                    {
                        var interactable = dial.GetComponent<IInteractableRadial>();
                        if (interactable != null)
                        {
                            var dialOptions = interactable.GetInteractionOptions(gameObject);
                            if (dialOptions != null) optionsList.AddRange(dialOptions);
                        }
                        else
                        {
                            optionsList.Add(new RadialMenuOption("Toggle", null, () => dial.Toggle()));
                        }
                    }

                    var container = FindBestPlacementContainer(hits);
                    if (container != null && container.CanPlace(_heldItem))
                    {
                        optionsList.Add(new RadialMenuOption("Place", null, () => TryPlaceHeldItemInContainer()));
                    }
                }
            }
        }
        else
        {
            if (_camera != null)
            {
                var hits = GetSortedInteractionHits();
                if (hits.Length > 0)
                {
                    string hitNames = "PlayerCarry HITS (empty hands): ";
                    foreach (var h in hits) hitNames += h.collider.gameObject.name + ", ";
                    Debug.Log(hitNames);

                    bool foundInteractable = false;
                    foreach (var h in hits)
                    {
                        var interactables = h.collider.GetComponentsInParent<IInteractableRadial>();
                        if (interactables != null && interactables.Length > 0)
                        {
                            foreach (var interactable in interactables)
                            {
                                var opts = interactable.GetInteractionOptions(gameObject);
                                if (opts != null) optionsList.AddRange(opts);
                            }
                            if (optionsList.Count > 0)
                            {
                                foundInteractable = true;
                                break;
                            }
                        }
                    }

                    if (!foundInteractable)
                    {
                        var dial = hits[0].collider.GetComponentInParent<StoveDial>();
                        if (dial != null)
                        {
                            optionsList.Add(new RadialMenuOption("Toggle", null, () => dial.Toggle()));
                        }

                        var carriable = hits[0].collider.GetComponentInParent<Carriable>();
                        if (carriable != null && !carriable.IsBeingCarried)
                        {
                            optionsList.Add(new RadialMenuOption("Pick Up", null, () => DoPickup(carriable)));
                        }
                    }
                }
            }
        }

        return optionsList.ToArray();
    }

    public void DoPickup(Carriable carriable)
    {
        carriable.Pickup(carryPoint);
        _heldItem = carriable;
        Debug.Log($"[PlayerCarry] Picked up: {carriable.name}");
    }

    private void DoDrop()
    {
        if (_heldItem == null) return;

        // Calculate throw velocity based on camera forward direction
        var throwVelocity = _camera.transform.forward * _heldItem.throwForce;

        _heldItem.Drop(throwVelocity);
        Debug.Log($"[PlayerCarry] Dropped: {_heldItem.name}");
        _heldItem = null;
    }

    private bool TryPlaceHeldItemInContainer()
    {
        if (_camera == null || _heldItem == null) return false;

        var hits = GetSortedInteractionHits();
        if (hits.Length == 0)
            return false;

        var container = FindBestPlacementContainer(hits);
        if (container == null)
            return false;

        if (!container.TryPlace(_heldItem))
            return true;

        Debug.Log($"[PlayerCarry] Placed {_heldItem.name} in {container.name}");
        _heldItem = null;
        return true;
    }

    private CookwareContainer FindBestPlacementContainer(RaycastHit[] hits)
    {
        CookwareContainer fallback = null;
        bool heldItemIsCookingObject = _heldItem.GetComponent<CookingObject>() != null;
        bool heldItemIsCookware = _heldItem.GetComponent<CookwareContainer>() != null;

        foreach (var hit in hits)
        {
            var container = hit.collider.GetComponentInParent<CookwareContainer>();
            if (container == null || container.transform == _heldItem.transform || container.transform.IsChildOf(_heldItem.transform))
                continue;

            bool containerIsStove = container.GetComponent<StoveStation>() != null;
            if (fallback == null)
                fallback = container;

            if (heldItemIsCookingObject && !containerIsStove)
                return container;

            if (heldItemIsCookware && containerIsStove)
                return container;
        }

        return fallback;
    }

    private void UpdateInteractionCircle()
    {
        if (_interactionCircle == null || _camera == null)
        {
            return;
        }

        _interactionCircle.Hide();

        var hits = GetSortedInteractionHits();
        if (hits.Length == 0)
        {
            return;
        }

        if (_heldItem != null)
        {
            var firstHit = hits[0];
            var dial = firstHit.collider.GetComponentInParent<StoveDial>();
            if (dial != null)
            {
                ShowCircleForHit(firstHit, toggleCircleColor, 0.14f);
                return;
            }

            var container = FindBestPlacementContainer(hits);
            if (container != null && container.CanPlace(_heldItem))
            {
                container.GetInteractionCircle(out var center, out var normal, out var radius);
                _interactionCircle.Show(center, normal, radius, placeCircleColor);
            }

            return;
        }

        var hit = hits[0];
        var hitDial = hit.collider.GetComponentInParent<StoveDial>();
        if (hitDial != null)
        {
            ShowCircleForHit(hit, toggleCircleColor, 0.14f);
            return;
        }

        var carriable = hit.collider.GetComponentInParent<Carriable>();
        if (carriable != null && !carriable.IsBeingCarried)
        {
            ShowCircleForObject(carriable.gameObject, pickupCircleColor);
        }
    }

    private RaycastHit[] GetSortedInteractionHits()
    {
        if (_camera == null)
        {
            return System.Array.Empty<RaycastHit>();
        }

        var ray = new Ray(_camera.transform.position, _camera.transform.forward);
        var hits = Physics.RaycastAll(ray, carryDistance, carriableLayers, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        return hits;
    }

    private void ShowCircleForHit(RaycastHit hit, Color color, float fallbackRadius)
    {
        float radius = fallbackRadius;
        var bounds = hit.collider.bounds;
        if (bounds.size.sqrMagnitude > 0.0001f)
        {
            radius = Mathf.Max(fallbackRadius, Mathf.Min(0.28f, Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z) * 1.2f));
        }

        _interactionCircle.Show(hit.point, hit.normal, radius, color);
    }

    private void ShowCircleForObject(GameObject target, Color color)
    {
        var bounds = GetWorldBounds(target);
        float radius = Mathf.Clamp(Mathf.Max(bounds.extents.x, bounds.extents.z) * 1.25f, 0.12f, 0.55f);
        var center = bounds.center;
        _interactionCircle.Show(center, Vector3.up, radius, color);
    }

    private static Bounds GetWorldBounds(GameObject target)
    {
        var renderers = target.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return new Bounds(target.transform.position, Vector3.one * 0.2f);
        }

        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return bounds;
    }

    /// <summary>
    /// Force-drop the held item (e.g. when player dies or is stunned).
    /// </summary>
    public void ForceDrop()
    {
        if (_heldItem != null)
        {
            _heldItem.Drop();
            _heldItem = null;
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (carryPoint == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(carryPoint.position, 0.1f);
        Gizmos.DrawRay(carryPoint.position, carryPoint.forward * 0.3f);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(carryPoint.position, 0.08f);
    }
#endif
}
