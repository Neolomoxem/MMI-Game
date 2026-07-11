using UnityEngine;
using UnityEngine.UI;

public class ChessGameUI : MonoBehaviour
{
    public static ChessGameUI Instance;
    
    private Text turnText;
    private Text statusText;
    private Text voiceHoverText;
    private Text voiceRawText;
    private Text voiceSchemeText;
    private Text voiceMoveText;
    private Text voiceResultText;

    void Awake()
    {
        Instance = this;
        CreateUI();
    }

    void CreateUI()
    {
        var canvasGo = new GameObject("ChessGameCanvas", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        var panel = new GameObject("StatusPanel", typeof(RectTransform));
        panel.transform.SetParent(canvasGo.transform, false);
        var rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0, -20);
        rt.sizeDelta = new Vector2(400, 100);

        var bg = panel.AddComponent<Image>();
        bg.color = new Color(0, 0, 0, 0.7f);

        var vlg = panel.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.MiddleCenter;
        
        turnText = CreateText(panel.transform, "TurnText", "White's Turn", 32);
        statusText = CreateText(panel.transform, "StatusText", "", 24);
        statusText.color = Color.yellow;

        CreateVoiceDebugOverlay(canvasGo.transform);
    }

    void CreateVoiceDebugOverlay(Transform canvas)
    {
        var panel = new GameObject("ChessVoiceDebugPanel", typeof(RectTransform));
        panel.transform.SetParent(canvas, false);

        var rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(16f, -16f);
        rt.sizeDelta = new Vector2(430f, 172f);

        var bg = panel.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.72f);

        var layout = panel.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(12, 12, 10, 10);
        layout.spacing = 4f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;

        var title = CreateDebugText(panel.transform, "VoiceDebugTitle", "Chess Voice Debug", 17, FontStyle.Bold);
        title.color = new Color(0.7f, 0.9f, 1f, 1f);

        voiceHoverText = CreateDebugText(panel.transform, "VoiceHoverText", "Hover: none", 15);
        voiceRawText = CreateDebugText(panel.transform, "VoiceRawText", "Heard: -", 15);
        voiceSchemeText = CreateDebugText(panel.transform, "VoiceSchemeText", "Scheme: -", 15);
        voiceMoveText = CreateDebugText(panel.transform, "VoiceMoveText", "Move: -", 15);
        voiceResultText = CreateDebugText(panel.transform, "VoiceResultText", "Result: waiting for command", 15);
        voiceResultText.color = new Color(1f, 1f, 1f, 0.88f);
    }

    Text CreateText(Transform parent, string name, string defaultText, int fontSize)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var txt = go.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = fontSize;
        txt.text = defaultText;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        return txt;
    }

    Text CreateDebugText(Transform parent, string name, string defaultText, int fontSize, FontStyle style = FontStyle.Normal)
    {
        var txt = CreateText(parent, name, defaultText, fontSize);
        txt.alignment = TextAnchor.MiddleLeft;
        txt.fontStyle = style;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        txt.color = new Color(1f, 1f, 1f, 0.9f);
        return txt;
    }

    public void UpdateState(string turn, string status)
    {
        if (turnText != null) turnText.text = turn;
        if (statusText != null) statusText.text = status;
    }

    public void UpdateVoiceHover(string hover)
    {
        if (voiceHoverText != null)
            voiceHoverText.text = $"Hover: {Clean(hover)}";
    }

    public void UpdateVoiceDebug(string rawText, string scheme, string move, string result, bool success)
    {
        if (voiceRawText != null)
            voiceRawText.text = $"Heard: {Clean(rawText)}";
        if (voiceSchemeText != null)
            voiceSchemeText.text = $"Scheme: {Clean(scheme)}";
        if (voiceMoveText != null)
            voiceMoveText.text = $"Move: {Clean(move)}";
        if (voiceResultText != null)
        {
            voiceResultText.text = $"Result: {Clean(result)}";
            voiceResultText.color = success
                ? new Color(0.35f, 1f, 0.55f, 0.95f)
                : new Color(1f, 0.55f, 0.35f, 0.95f);
        }
    }

    private static string Clean(string text)
    {
        return string.IsNullOrWhiteSpace(text) ? "-" : text;
    }
}
