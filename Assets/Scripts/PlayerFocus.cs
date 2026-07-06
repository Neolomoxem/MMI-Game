using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Screen-center reticle that picks the nearest VoiceObject/VoiceSubject
/// within the reticle circle. Exposes FocusedObject, FocusedVoiceObject,
/// and FocusedVoiceSubject for other systems (e.g., voice commands).
/// </summary>
public class PlayerFocus : MonoBehaviour
{
    [Header("Reticle")]
    [Tooltip("Diameter as fraction of screen height (0.5 = 50% of screen)")]
    [SerializeField, Range(0.1f, 1f)] private float reticleSize = 0.5f;
    [Tooltip("Thickness of the reticle ring")]
    [SerializeField] private float reticleThickness = 2f;
    [Tooltip("How often to update focus (seconds)")]
    [SerializeField] private float updateInterval = 0.1f;
    [Tooltip("Direct center-screen raycast distance. Direct hits win over loose reticle focus.")]
    [SerializeField] private float focusRayDistance = 4f;

    [Header("Debug")]
    [SerializeField] private bool showDebugPanel = true;

    // ─── Exposed Focus ───
    public GameObject FocusedObject { get; private set; }
    public VoiceObject FocusedVoiceObject { get; private set; }
    public VoiceSubject FocusedVoiceSubject { get; private set; }
    public float FocusedObjectDistance { get; private set; }
    public float FocusedSubjectDistance { get; private set; }
    // Convenience: best combined distance
    public float FocusedDistance => Mathf.Min(FocusedObjectDistance, FocusedSubjectDistance);

    // ─── Internals ───
    private Camera _cam;
    private Canvas _canvas;
    private Image _reticleRing;
    private Image _reticleDot;
    private Text _focusDebugText;
    private Image _focusDebugBg;
    private float _nextUpdateTime;
    private Vector2 _screenCenter;
    private float _currentRadius;
    private Vector2Int _lastScreenSize;
    private PlayerCarry _playerCarry;

    // Cached potential targets
    private readonly List<VoiceObject> _voiceObjects = new();
    private readonly List<VoiceSubject> _voiceSubjects = new();
    private GameObject _lastFocusedObj;   // for outline toggling
    private GameObject _lastFocusedSubj;  // for outline toggling

    // ──────────────────────────────────────

    private void Awake()
    {
        _cam = Camera.main;
        _playerCarry = FindFirstObjectByType<PlayerCarry>();
        CreateHUD();
    }

    private void Update()
    {
        _screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        _currentRadius = Screen.height * reticleSize * 0.5f;

        // Resize reticle if screen changed
        var currentSize = new Vector2Int(Screen.width, Screen.height);
        if (currentSize != _lastScreenSize)
        {
            _lastScreenSize = currentSize;
            var ringRect = _reticleRing.GetComponent<RectTransform>();
            ringRect.sizeDelta = new Vector2(_currentRadius * 2f, _currentRadius * 2f);
            _reticleRing.sprite = CreateRingSprite((int)(_currentRadius * 2f));
        }

        if (Time.time >= _nextUpdateTime)
        {
            _nextUpdateTime = Time.time + updateInterval;
            UpdateFocus();
        }
    }

    // ──────────────────────────────────────
    // HUD
    // ──────────────────────────────────────

    private void CreateHUD()
    {
        // Canvas
        var canvasGo = new GameObject("FocusCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform);
        _canvas = canvasGo.GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 1000;

        // Reticle ring
        var ringGo = new GameObject("ReticleRing", typeof(Image));
        ringGo.transform.SetParent(canvasGo.transform, false);
        _reticleRing = ringGo.GetComponent<Image>();
        _reticleRing.sprite = CreateRingSprite(128); // placeholder, resized in Update
        _reticleRing.color = new Color(1f, 1f, 1f, 0.5f);

        var ringRect = ringGo.GetComponent<RectTransform>();
        ringRect.sizeDelta = new Vector2(128f, 128f);
        ringRect.anchoredPosition = Vector2.zero;

        // Center dot
        var dotGo = new GameObject("ReticleDot", typeof(Image));
        dotGo.transform.SetParent(canvasGo.transform, false);
        _reticleDot = dotGo.GetComponent<Image>();
        _reticleDot.color = new Color(1f, 1f, 1f, 0.7f);

        var dotRect = dotGo.GetComponent<RectTransform>();
        dotRect.sizeDelta = new Vector2(4f, 4f);
        dotRect.anchoredPosition = Vector2.zero;

        // Debug panel (top-right)
        var debugBgGo = new GameObject("FocusDebugBg", typeof(Image));
        debugBgGo.transform.SetParent(canvasGo.transform, false);
        _focusDebugBg = debugBgGo.GetComponent<Image>();
        _focusDebugBg.color = new Color(0f, 0f, 0f, 0.6f);

        var dbgRect = debugBgGo.GetComponent<RectTransform>();
        dbgRect.anchorMin = new Vector2(1f, 1f);
        dbgRect.anchorMax = new Vector2(1f, 1f);
        dbgRect.pivot = new Vector2(1f, 1f);
        dbgRect.sizeDelta = new Vector2(300f, 80f);
        dbgRect.anchoredPosition = new Vector2(-10f, -10f);

        var debugTextGo = new GameObject("FocusDebugText", typeof(Text));
        debugTextGo.transform.SetParent(debugBgGo.transform, false);
        _focusDebugText = debugTextGo.GetComponent<Text>();
        _focusDebugText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _focusDebugText.fontSize = 13;
        _focusDebugText.alignment = TextAnchor.UpperLeft;
        _focusDebugText.color = new Color(1f, 1f, 1f, 0.9f);

        var dbgTextRect = debugTextGo.GetComponent<RectTransform>();
        dbgTextRect.anchorMin = Vector2.zero;
        dbgTextRect.anchorMax = Vector2.one;
        dbgTextRect.offsetMin = new Vector2(6f, 4f);
        dbgTextRect.offsetMax = new Vector2(-6f, -4f);
    }

    // ──────────────────────────────────────
    // Focus Logic
    // ──────────────────────────────────────

    private void UpdateFocus()
    {
        // Clear previous
        FocusedObject = null;
        FocusedVoiceObject = null;
        FocusedVoiceSubject = null;
        FocusedObjectDistance = float.MaxValue;
        FocusedSubjectDistance = float.MaxValue;

        if (_cam == null) { _cam = Camera.main; if (_cam == null) return; }

        GameObject playerHeldObj = _playerCarry != null && _playerCarry.HeldItem != null 
            ? _playerCarry.HeldItem.gameObject 
            : null;

        FindObjectsOfTypeSorted();

        GameObject bestObjTarget = null;
        GameObject bestSubjTarget = null;
        float bestObjDist = _currentRadius;
        float bestSubjDist = _currentRadius;

        FindDirectRaycastFocus(out var directObject, out var directSubject, playerHeldObj);
        if (directObject != null)
        {
            bestObjTarget = directObject.gameObject;
            bestObjDist = 0f;
        }
        if (directSubject != null)
        {
            bestSubjTarget = directSubject.gameObject;
            bestSubjDist = 0f;
        }

        // ── Find nearest VoiceObject ──
        foreach (var vo in _voiceObjects)
        {
            if (vo == null) continue;
            var go = vo.gameObject;
            if (!go.activeInHierarchy) continue;
            if (playerHeldObj != null && go.transform.IsChildOf(playerHeldObj.transform)) continue;

            var sp = _cam.WorldToScreenPoint(go.transform.position);
            if (sp.z < 0f) continue;

            float dist = Vector2.Distance(new Vector2(sp.x, sp.y), _screenCenter);
            if (dist < bestObjDist)
            {
                bestObjDist = dist;
                bestObjTarget = go;
            }
        }

        // ── Find nearest VoiceSubject ──
        foreach (var vs in _voiceSubjects)
        {
            if (vs == null) continue;
            var go = vs.gameObject;
            if (!go.activeInHierarchy) continue;
            if (playerHeldObj != null && go.transform.IsChildOf(playerHeldObj.transform)) continue;

            var sp = _cam.WorldToScreenPoint(go.transform.position);
            if (sp.z < 0f) continue;

            float dist = Vector2.Distance(new Vector2(sp.x, sp.y), _screenCenter);
            if (dist < bestSubjDist)
            {
                bestSubjDist = dist;
                bestSubjTarget = go;
            }
        }

        // ── Apply object focus ──
        if (bestObjTarget != null)
        {
            FocusedVoiceObject = bestObjTarget.GetComponent<VoiceObject>();
            FocusedObjectDistance = bestObjDist;
            if (FocusedObject == null || bestObjDist < FocusedObjectDistance)
                FocusedObject = bestObjTarget;
        }

        // ── Apply subject focus ──
        if (bestSubjTarget != null)
        {
            FocusedVoiceSubject = bestSubjTarget.GetComponent<VoiceSubject>();
            FocusedSubjectDistance = bestSubjDist;
        }

        // ── Reticle color ──
        bool hasObj = FocusedVoiceObject != null;
        bool hasSubj = FocusedVoiceSubject != null;
        if (hasObj && hasSubj)
            _reticleRing.color = new Color(0.8f, 0.5f, 0.9f, 0.6f); // purple: both
        else if (hasObj)
            _reticleRing.color = new Color(1f, 0.4f, 0.6f, 0.6f);    // pink: object
        else if (hasSubj)
            _reticleRing.color = new Color(0.4f, 0.6f, 1f, 0.6f);    // blue: subject
        else
            _reticleRing.color = new Color(1f, 1f, 1f, 0.35f);        // dim white

        // ── Outline toggles ──
        if (bestObjTarget != _lastFocusedObj)
        {
            RemoveOutlineFrom(_lastFocusedObj);
            AddOutlineTo(bestObjTarget);
            _lastFocusedObj = bestObjTarget;
        }
        if (bestSubjTarget != _lastFocusedSubj)
        {
            RemoveOutlineFrom(_lastFocusedSubj);
            AddOutlineTo(bestSubjTarget, new Color(0.3f, 0.7f, 1f, 0.4f)); // blue outline for subjects
            _lastFocusedSubj = bestSubjTarget;
        }

        // Clear outlines if lost focus
        if (bestObjTarget == null && _lastFocusedObj != null) { RemoveOutlineFrom(_lastFocusedObj); _lastFocusedObj = null; }
        if (bestSubjTarget == null && _lastFocusedSubj != null) { RemoveOutlineFrom(_lastFocusedSubj); _lastFocusedSubj = null; }

        UpdateDebugPanel();
    }

    private void FindObjectsOfTypeSorted()
    {
        _voiceObjects.Clear();
        _voiceSubjects.Clear();
        _voiceObjects.AddRange(FindObjectsByType<VoiceObject>());
        _voiceSubjects.AddRange(FindObjectsByType<VoiceSubject>());
    }

    private void FindDirectRaycastFocus(out VoiceObject directObject, out VoiceSubject directSubject, GameObject ignoreObj = null)
    {
        directObject = null;
        directSubject = null;

        var ray = new Ray(_cam.transform.position, _cam.transform.forward);
        var hits = Physics.RaycastAll(ray, focusRayDistance);
        if (hits.Length == 0) return;

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            if (directObject == null)
            {
                var vo = hit.collider.GetComponentInParent<VoiceObject>();
                if (vo != null && (ignoreObj == null || !vo.transform.IsChildOf(ignoreObj.transform)))
                    directObject = vo;
            }

            if (directSubject == null)
            {
                var vs = hit.collider.GetComponentInParent<VoiceSubject>();
                if (vs != null && (ignoreObj == null || !vs.transform.IsChildOf(ignoreObj.transform)))
                    directSubject = vs;
            }

            if (directObject != null || directSubject != null)
                return;
        }
    }

    // ──────────────────────────────────────
    // Debug
    // ──────────────────────────────────────

    private void UpdateDebugPanel()
    {
        if (!showDebugPanel)
        {
            _focusDebugText.text = "";
            _focusDebugBg.color = new Color(0f, 0f, 0f, 0f);
            return;
        }

        _focusDebugBg.color = new Color(0f, 0f, 0f, 0.6f);

        var sb = new System.Text.StringBuilder();

        // Object focus
        if (FocusedVoiceObject != null)
        {
            float d = FocusedObjectDistance;
            string dc = d < _currentRadius * 0.5f ? "#00ff88" : "#ffaa00";
            sb.AppendLine($"<b><color=#ff6688>◆ Object:</color></b> {FocusedVoiceObject.DisplayName}");
            sb.AppendLine($"  dist: <color={dc}>{d:F0}px</color>  keys: {string.Join(", ", FocusedVoiceObject.Keywords)}");
        }
        else
        {
            sb.AppendLine("<color=#666666>◆ Object: none</color>");
        }

        // Subject focus
        if (FocusedVoiceSubject != null)
        {
            float d = FocusedSubjectDistance;
            string dc = d < _currentRadius * 0.5f ? "#00ff88" : "#ffaa00";
            sb.AppendLine($"<b><color=#4488ff>◆ Subject:</color></b> {FocusedVoiceSubject.DisplayName}");
            sb.AppendLine($"  dist: <color={dc}>{d:F0}px</color>  keys: {string.Join(", ", FocusedVoiceSubject.Keywords)}");
        }
        else
        {
            sb.AppendLine("<color=#666666>◆ Subject: none</color>");
        }

        sb.Append($"radius: {_currentRadius:F0}px");

        _focusDebugText.text = sb.ToString();
    }

    // ──────────────────────────────────────
    // Reticle Sprite Generation
    // ──────────────────────────────────────

    private Sprite CreateRingSprite(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var center = size * 0.5f;
        float outerR = center;
        float innerR = center - reticleThickness;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = (dist <= outerR && dist >= innerR) ? 1f : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    // ──────────────────────────────────────
    // Outline Helpers
    // ──────────────────────────────────────

    private void AddOutlineTo(GameObject target, Color? color = null)
    {
        if (target == null) return;
        var outline = target.GetComponent<FocusOutline>();
        if (outline == null)
            outline = target.AddComponent<FocusOutline>();
        if (color.HasValue)
            outline.SetColor(color.Value);
        outline.enabled = true;
    }

    private void RemoveOutlineFrom(GameObject target)
    {
        if (target == null) return;
        var outline = target.GetComponent<FocusOutline>();
        if (outline != null)
            outline.enabled = false;
    }
}
