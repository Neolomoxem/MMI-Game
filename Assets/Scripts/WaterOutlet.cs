using UnityEngine;

public class WaterOutlet : MonoBehaviour, IInteractableRadial
{
    public RadialMenuOption[] GetInteractionOptions(GameObject interactor)
    {
        return new RadialMenuOption[]
        {
            new RadialMenuOption("Wash", null, () => WashItem(interactor)),
            new RadialMenuOption("Dispense Water", null, () => DispenseWater(interactor))
        };
    }

    private void WashItem(GameObject interactor)
    {
        var carry = interactor.GetComponent<PlayerCarry>();
        if (carry != null && carry.HeldItem != null)
        {
            Debug.Log($"Washing {carry.HeldItem.name} at the Water Outlet.");
        }
        else
        {
            Debug.Log("Nothing to wash.");
        }
    }

    private void DispenseWater(GameObject interactor)
    {
        Debug.Log("Dispensing water...");
    }
}
