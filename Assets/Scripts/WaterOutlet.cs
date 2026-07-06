using UnityEngine;

public class WaterOutlet : MonoBehaviour, IInteractableRadial
{
    private VoiceSubject _voiceSubject;

    private void Start()
    {
        _voiceSubject = GetComponent<VoiceSubject>();
        if (_voiceSubject == null)
        {
            _voiceSubject = gameObject.AddComponent<VoiceSubject>();
            _voiceSubject.DisplayName = "Water Outlet";
            _voiceSubject.Keywords = new string[] { "water", "outlet", "faucet", "tap", "sink" };
        }
    }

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
        if (carry != null && carry.HeldVoiceObject != null)
        {
            Debug.Log($"Washing {carry.HeldVoiceObject.DisplayName} at the Water Outlet.");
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
