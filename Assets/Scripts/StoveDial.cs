using UnityEngine;

public class StoveDial : MonoBehaviour
{
    [SerializeField] private StoveStation station;

    public void Configure(StoveStation targetStation)
    {
        station = targetStation;
    }

    public void Toggle()
    {
        if (station != null)
            station.ToggleHeat();
    }
}
