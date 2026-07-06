using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Attach to the PlayerCapsule. Press 'F' while looking at a Carriable
/// to command the nearest idle sous chef to fetch it and bring it to you.
/// </summary>
public class SousChefCommander : MonoBehaviour
{
    [Header("Input")]
    [Tooltip("Key to press to command a sous chef")]
    [SerializeField] private Key commandKey = Key.F;

    [Header("Command Settings")]
    [Tooltip("How close the sous chef gets before dropping the item")]
    [SerializeField] private float deliverDistance = 1.5f;

    [Header("Feedback")]
    [Tooltip("Show debug logs in the console")]
    [SerializeField] private bool verboseLogging = true;

    private PlayerFocus _focus;

    private void Start()
    {
        _focus = GetComponent<PlayerFocus>();
        if (_focus == null)
            Debug.LogError("[SousChefCommander] No PlayerFocus found on " + gameObject.name);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current[commandKey].wasPressedThisFrame)
        {
            TryCommandSousChef();
        }
    }

    private void TryCommandSousChef()
    {
        // 1. Check if we're focused on something carriable
        if (_focus == null) return;

        var focused = _focus.FocusedObject;
        if (focused == null)
        {
            if (verboseLogging)
                Debug.Log("[SousChefCommander] Nothing focused. Look at an ingredient first.");
            return;
        }

        var carriable = focused.GetComponentInParent<Carriable>();
        if (carriable == null)
        {
            if (verboseLogging)
                Debug.Log($"[SousChefCommander] '{focused.name}' is not a Carriable object.");
            return;
        }

        if (carriable.IsBeingCarried)
        {
            if (verboseLogging)
                Debug.Log($"[SousChefCommander] '{carriable.name}' is already being carried.");
            return;
        }

        // 2. Find the nearest idle sous chef
        var nearestChef = FindNearestIdleChef();
        if (nearestChef == null)
        {
            if (verboseLogging)
                Debug.Log("[SousChefCommander] No idle sous chef available!");
            return;
        }

        // 3. Command them
        var carry = nearestChef.GetComponent<SousChefCarry>();
        if (carry != null)
        {
            carry.deliverRange = deliverDistance; // Override delivery range
            bool accepted = carry.GoFetch(carriable, transform);
            if (accepted)
            {
                Debug.Log($"[SousChefCommander] {nearestChef.name} is fetching {carriable.name}!");
            }
        }
    }

    private GameObject FindNearestIdleChef()
    {
        var allChefs = FindObjectsByType<SousChefCarry>();
        GameObject nearest = null;
        float nearestDist = float.MaxValue;

        foreach (var carry in allChefs)
        {
            if (carry.IsBusy) continue;

            var dist = Vector3.Distance(transform.position, carry.transform.position);
            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest = carry.gameObject;
            }
        }

        return nearest;
    }
}
