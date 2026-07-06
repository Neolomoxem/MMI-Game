using UnityEngine;

public class StoveStation : MonoBehaviour
{
    [SerializeField] private string displayName = "Stove Station";
    [SerializeField] private Renderer heatRenderer;
    [SerializeField] private Transform dialKnob;

    private readonly Color _offColor = new(0.08f, 0.08f, 0.08f);
    private readonly Color _onColor = new(1f, 0.28f, 0.05f);
    private bool _heatOn;

    public bool HeatOn => _heatOn;

    public void Configure(string stationName, Renderer stationHeatRenderer, Transform stationDialKnob)
    {
        displayName = stationName;
        heatRenderer = stationHeatRenderer;
        dialKnob = stationDialKnob;
        ApplyVisuals();
    }

    public void ToggleHeat()
    {
        SetHeat(!_heatOn);
    }

    public void SetHeat(bool on)
    {
        _heatOn = on;
        ApplyVisuals();
        Debug.Log($"[StoveStation] {displayName} heat {(_heatOn ? "on" : "off")}");
    }

    private void Awake()
    {
        ApplyVisuals();
    }

    private void ApplyVisuals()
    {
        if (heatRenderer != null)
            heatRenderer.material.color = _heatOn ? _onColor : _offColor;

        if (dialKnob != null)
            dialKnob.localRotation = _heatOn ? Quaternion.Euler(90f, 0f, -55f) : Quaternion.Euler(90f, 0f, 0f);
    }
}
