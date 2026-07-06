using UnityEngine;
using UnityEngine.UI;

public class ChessGameUI : MonoBehaviour
{
    public static ChessGameUI Instance;
    
    private Text turnText;
    private Text statusText;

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

    public void UpdateState(string turn, string status)
    {
        if (turnText != null) turnText.text = turn;
        if (statusText != null) statusText.text = status;
    }
}
