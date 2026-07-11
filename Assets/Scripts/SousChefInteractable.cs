using UnityEngine;

public class SousChefInteractable : MonoBehaviour, IInteractableRadial
{
    private void Start()
    {
        if (transform.Find("InteractionHitbox") != null)
            return;

        var hitBox = new GameObject("InteractionHitbox");
        hitBox.transform.SetParent(transform, false);
        hitBox.layer = LayerMask.NameToLayer("Default");

        var col = hitBox.AddComponent<CapsuleCollider>();
        col.isTrigger = true;
        col.height = 2f;
        col.radius = 0.6f;
        col.center = new Vector3(0, 1f, 0);
    }

    public RadialMenuOption[] GetInteractionOptions(GameObject interactor)
    {
        return System.Array.Empty<RadialMenuOption>();
    }
}
