using UnityEngine;

public enum CookingObjectKind
{
    Steak,
    Eggs,
    Tofu
}

public enum CookingState
{
    Raw,
    Cooking,
    Cooked,
    Fried,
    Burnt
}

public class CookingObject : MonoBehaviour
{
    [Header("Food")]
    [SerializeField] private CookingObjectKind kind;
    [SerializeField] private string displayName = "Food";

    [Header("Cooking")]
    [SerializeField, Min(0.1f)] private float secondsToCook = 8f;
    [SerializeField, Min(0.1f)] private float secondsToBurn = 16f;

    [Header("Visuals")]
    [SerializeField] private Color rawColor = Color.white;
    [SerializeField] private Color cookedColor = Color.white;
    [SerializeField] private Color friedColor = Color.white;
    [SerializeField] private Color burntColor = Color.black;
    [SerializeField] private Renderer[] visualRenderers;

    private float heatSeconds;
    private CookingState state = CookingState.Raw;

    public CookingObjectKind Kind => kind;
    public string DisplayName => displayName;
    public CookingState State => state;
    public float CookProgress => Mathf.Clamp01(heatSeconds / secondsToCook);
    public float BurnProgress => Mathf.Clamp01((heatSeconds - secondsToCook) / Mathf.Max(0.1f, secondsToBurn - secondsToCook));
    public bool IsOnHeat => FindActiveHeatSource() != null;

    public void Configure(
        CookingObjectKind objectKind,
        string objectDisplayName,
        float cookSeconds,
        float burnSeconds,
        Color raw,
        Color cooked,
        Color fried,
        Color burnt,
        Renderer[] renderers)
    {
        kind = objectKind;
        displayName = objectDisplayName;
        secondsToCook = Mathf.Max(0.1f, cookSeconds);
        secondsToBurn = Mathf.Max(secondsToCook + 0.1f, burnSeconds);
        rawColor = raw;
        cookedColor = cooked;
        friedColor = fried;
        burntColor = burnt;
        visualRenderers = renderers;
        ApplyVisuals();
    }

    private void Awake()
    {
        if (visualRenderers == null || visualRenderers.Length == 0)
        {
            visualRenderers = GetComponentsInChildren<Renderer>();
        }

        ApplyVisuals();
    }

    private void Update()
    {
        if (FindActiveHeatSource() == null)
        {
            return;
        }

        heatSeconds += Time.deltaTime;
        var nextState = GetStateForHeatTime();
        if (nextState != state)
        {
            state = nextState;
            Debug.Log($"[CookingObject] {displayName} is now {state}");
        }

        ApplyVisuals();
    }

    private CookingState GetStateForHeatTime()
    {
        if (heatSeconds >= secondsToBurn)
        {
            return CookingState.Burnt;
        }

        if (heatSeconds >= secondsToCook)
        {
            return GetProcessedStateForCurrentContainer();
        }

        return heatSeconds > 0f ? CookingState.Cooking : CookingState.Raw;
    }

    private CookingState GetProcessedStateForCurrentContainer()
    {
        if (state == CookingState.Fried)
        {
            return CookingState.Fried;
        }

        return IsInPan() ? CookingState.Fried : CookingState.Cooked;
    }

    private bool IsInPan()
    {
        var container = GetComponentInParent<CookwareContainer>();
        if (container == null)
        {
            return false;
        }

        var voice = container.GetComponent<VoiceObject>();
        if (voice != null && voice.DisplayName == "Pan")
        {
            return true;
        }

        return container.name.Contains("Pan");
    }

    private StoveStation FindActiveHeatSource()
    {
        var station = GetComponentInParent<StoveStation>();
        return station != null && station.HeatOn ? station : null;
    }

    private void ApplyVisuals()
    {
        if (visualRenderers == null)
        {
            return;
        }

        Color color = GetCurrentColor();
        foreach (var visualRenderer in visualRenderers)
        {
            if (visualRenderer == null)
            {
                continue;
            }

            visualRenderer.material.color = color;
        }
    }

    private Color GetCurrentColor()
    {
        if (heatSeconds <= secondsToCook)
        {
            float t = Mathf.Clamp01(heatSeconds / secondsToCook);
            return Color.Lerp(rawColor, GetProcessedColorForCurrentContainer(), t);
        }

        float burnT = Mathf.Clamp01((heatSeconds - secondsToCook) / Mathf.Max(0.1f, secondsToBurn - secondsToCook));
        Color processedColor = state == CookingState.Fried ? friedColor : cookedColor;
        return Color.Lerp(processedColor, burntColor, burnT);
    }

    private Color GetProcessedColorForCurrentContainer()
    {
        return IsInPan() ? friedColor : cookedColor;
    }
}
