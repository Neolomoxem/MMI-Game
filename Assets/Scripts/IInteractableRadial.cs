using UnityEngine;

public interface IInteractableRadial
{
    RadialMenuOption[] GetInteractionOptions(GameObject interactor);
}
