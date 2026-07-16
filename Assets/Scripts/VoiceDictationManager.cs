using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
#if UNITY_STANDALONE_WIN
using UnityEngine.Windows.Speech;
#endif

/// <summary>
/// Push-to-talk voice dictation using Windows DictationRecognizer.
/// Hold V to record, release to finalize. Live hypothesis shown at bottom of screen.
/// Auto-creates a Canvas HUD at runtime — no scene setup needed.
/// </summary>
public class VoiceDictationManager : MonoBehaviour
{
    [Header("Input")]
    [Tooltip("The PlayerInput component (on the PlayerCapsule). Auto-finds if left empty.")]
    [SerializeField] private PlayerInput playerInput;

    [Header("HUD Display")]
    [Tooltip("How long the final result stays on screen before fading to the hint (seconds)")]
    [SerializeField] private float resultDisplayDuration = 3f;
    [Tooltip("Font size for the dictation text")]
    [SerializeField] private int fontSize = 28;

    // Runtime state
    private enum State { Idle, Recording, Processing }
    private State _state = State.Idle;

    // UI elements (auto-created)
    private Canvas _canvas;
    private Text _dictationText;
    private Image _bgPanel;
    private Image _indicatorDot;

    // Second bar for parsed commands
    private Image _commandBar;
    private Text _commandText;

    // Removed debug overlay

    // Dictation
#if UNITY_STANDALONE_WIN
    private DictationRecognizer _dictationRecognizer;
#endif
    private float _resultTimer;
    private System.Collections.Generic.List<string> _fragments = new();
    private string _lastHypothesis = "";
    private bool _needsRestart;

    // Parser
    private VoiceCommandParser _commandParser;

    // Input
    private InputAction _voiceCommandAction;
    private bool _pttHeld; // direct tracking

    // Visual pulse
    private float _pulseTime;

    // Cached colors
    private static readonly Color IdleDotColor     = new Color(0.35f, 0.35f, 0.35f);
    private static readonly Color RecordDotColor   = new Color(1f, 0.15f, 0.15f);
    private static readonly Color ProcessDotColor  = new Color(0.2f, 0.75f, 0.2f);
    private static readonly Color ErrorDotColor    = new Color(0.9f, 0.25f, 0.25f);
    private static readonly Color IdleBgColor      = new Color(0f, 0f, 0f, 0.55f);
    private static readonly Color RecordBgColor    = new Color(0.15f, 0f, 0f, 0.7f);
    private static readonly Color ProcessBgColor   = new Color(0f, 0.08f, 0f, 0.7f);
    private static readonly Color IdleTextColor    = new Color(1f, 1f, 1f, 0.35f);
    private static readonly Color RecordTextColor  = new Color(1f, 1f, 1f, 0.95f);
    private static readonly Color ResultTextColor  = new Color(1f, 1f, 1f, 1f);
    private static readonly Color ErrorTextColor   = new Color(1f, 0.4f, 0.4f, 1f);

    // ──────────────────────────────────────
    // Unity Lifecycle
    // ──────────────────────────────────────

    private void Awake()
    {
        CreateHUD();
    }

    private void Start()
    {
        // Use standalone input action instead of requiring PlayerInput
        _voiceCommandAction = new InputAction(type: InputActionType.Button, binding: "<Keyboard>/v");
        _voiceCommandAction.Enable();

        _voiceCommandAction.started  += OnVoiceCommandStarted;
        _voiceCommandAction.canceled += OnVoiceCommandCanceled;

        _commandParser = FindAnyObjectByType<VoiceCommandParser>();
        if (_commandParser != null)
            _commandParser.OnCommandParsed += OnCommandParsed;

        InitializeDictation();
        ApplyIdleUI();
    }

    private void Update()
    {
        // Pulse the indicator dot during recording
        if (_state == State.Recording)
        {
            _pulseTime += Time.deltaTime * 4f;
            float pulse = 0.6f + 0.4f * Mathf.Sin(_pulseTime);
            _indicatorDot.color = new Color(RecordDotColor.r, RecordDotColor.g, RecordDotColor.b, pulse);
        }

        // Deferred recognizer restart (can't restart from within DictationComplete callback)
        if (_needsRestart && _pttHeld)
        {
            _needsRestart = false;
#if UNITY_STANDALONE_WIN
            if (_dictationRecognizer != null && _dictationRecognizer.Status == SpeechSystemStatus.Stopped)
            {
                _dictationRecognizer.Start();
                Debug.Log("[VoiceDictation] ↻ Recognizer restarted");
            }
#endif
        }

        // Countdown result display timer
        if (_resultTimer > 0f)
        {
            _resultTimer -= Time.deltaTime;
            if (_resultTimer <= 0f)
                ApplyIdleUI();
        }
    }

    private void OnDestroy()
    {
        if (_voiceCommandAction != null)
        {
            _voiceCommandAction.started  -= OnVoiceCommandStarted;
            _voiceCommandAction.canceled -= OnVoiceCommandCanceled;
        }

        if (_commandParser != null)
            _commandParser.OnCommandParsed -= OnCommandParsed;

#if UNITY_STANDALONE_WIN
        if (_dictationRecognizer != null)
        {
            if (_dictationRecognizer.Status == SpeechSystemStatus.Running)
                _dictationRecognizer.Stop();
            _dictationRecognizer.DictationHypothesis -= OnDictationHypothesis;
            _dictationRecognizer.DictationResult -= OnDictationResult;
            _dictationRecognizer.DictationComplete -= OnDictationComplete;
            _dictationRecognizer.DictationError -= OnDictationError;
            _dictationRecognizer.Dispose();
        }
#endif
    }

    // ──────────────────────────────────────
    // Input Event Handlers
    // ──────────────────────────────────────

    private void OnVoiceCommandStarted(InputAction.CallbackContext ctx)
    {
        Debug.Log("[VoiceDictation] V pressed — starting recording");
        _pttHeld = true;
        StartRecording();
    }

    private void OnVoiceCommandCanceled(InputAction.CallbackContext ctx)
    {
        Debug.Log("[VoiceDictation] V released — stopping recording");
        _pttHeld = false;
        StopRecording();
    }

    // ──────────────────────────────────────
    // HUD Creation (self-contained)
    // ──────────────────────────────────────

    private void CreateHUD()
    {
        // Canvas
        var canvasGo = new GameObject("VoiceDictationCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform);
        _canvas = canvasGo.GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 999;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Background panel
        var bgGo = new GameObject("DictationPanel", typeof(Image));
        bgGo.transform.SetParent(canvasGo.transform, false);
        _bgPanel = bgGo.GetComponent<Image>();

        var bgRect = bgGo.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0f, 0f);
        bgRect.anchorMax = new Vector2(1f, 0f);
        bgRect.pivot = new Vector2(0.5f, 0f);
        bgRect.sizeDelta = new Vector2(0f, 100f);
        bgRect.anchoredPosition = new Vector2(0f, 20f);

        // Recording indicator dot
        var dotGo = new GameObject("IndicatorDot", typeof(Image));
        dotGo.transform.SetParent(bgGo.transform, false);
        _indicatorDot = dotGo.GetComponent<Image>();

        var dotRect = dotGo.GetComponent<RectTransform>();
        dotRect.anchorMin = new Vector2(0f, 0.5f);
        dotRect.anchorMax = new Vector2(0f, 0.5f);
        dotRect.pivot = new Vector2(0f, 0.5f);
        dotRect.sizeDelta = new Vector2(20f, 20f);
        dotRect.anchoredPosition = new Vector2(24f, 0f);

        // Dictation text
        var textGo = new GameObject("DictationText", typeof(Text));
        textGo.transform.SetParent(bgGo.transform, false);
        _dictationText = textGo.GetComponent<Text>();
        _dictationText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _dictationText.fontSize = fontSize;
        _dictationText.alignment = TextAnchor.MiddleLeft;
        _dictationText.horizontalOverflow = HorizontalWrapMode.Overflow;

        var textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(56f, 0f);
        textRect.offsetMax = new Vector2(-20f, 0f);

        // Required attribution for the chess piece mesh set, kept subtle and
        // layered over the lower-right of the voice bar.
        var attributionGo = new GameObject("ChessPieceAttribution", typeof(Text));
        attributionGo.transform.SetParent(bgGo.transform, false);
        var attributionText = attributionGo.GetComponent<Text>();
        attributionText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        attributionText.fontSize = 11;
        attributionText.text = "\u201cChess Pieces Low Poly (fixed)\u201d by Adventure Dude \u00b7 CC BY 4.0";
        attributionText.alignment = TextAnchor.LowerRight;
        attributionText.color = new Color(1f, 1f, 1f, 0.56f);
        attributionText.raycastTarget = false;

        var attributionRect = attributionGo.GetComponent<RectTransform>();
        attributionRect.anchorMin = new Vector2(1f, 0f);
        attributionRect.anchorMax = new Vector2(1f, 0f);
        attributionRect.pivot = new Vector2(1f, 0f);
        attributionRect.sizeDelta = new Vector2(430f, 22f);
        attributionRect.anchoredPosition = new Vector2(-14f, 6f);

        // ── Second bar: parsed command display ──
        var cmdGo = new GameObject("CommandPanel", typeof(Image));
        cmdGo.transform.SetParent(canvasGo.transform, false);
        _commandBar = cmdGo.GetComponent<Image>();
        _commandBar.color = new Color(0f, 0f, 0f, 0.45f);

        var cmdRect = cmdGo.GetComponent<RectTransform>();
        cmdRect.anchorMin = new Vector2(0f, 0f);
        cmdRect.anchorMax = new Vector2(1f, 0f);
        cmdRect.pivot = new Vector2(0.5f, 0f);
        cmdRect.sizeDelta = new Vector2(0f, 30f);
        cmdRect.anchoredPosition = new Vector2(0f, 120f);

        var cmdTextGo = new GameObject("CommandText", typeof(Text));
        cmdTextGo.transform.SetParent(cmdGo.transform, false);
        _commandText = cmdTextGo.GetComponent<Text>();
        _commandText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _commandText.fontSize = 16;
        _commandText.alignment = TextAnchor.MiddleCenter;
        _commandText.color = new Color(1f, 1f, 1f, 0f);

        var cmdTextRect = cmdTextGo.GetComponent<RectTransform>();
        cmdTextRect.anchorMin = Vector2.zero;
        cmdTextRect.anchorMax = Vector2.one;
        cmdTextRect.offsetMin = new Vector2(10f, 0f);
        cmdTextRect.offsetMax = new Vector2(-10f, 0f);

        // ── Debug overlay removed ──
    }

    // ──────────────────────────────────────
    // Dictation Initialization
    // ──────────────────────────────────────

    private void InitializeDictation()
    {
#if UNITY_STANDALONE_WIN
        try
        {
            _dictationRecognizer = new DictationRecognizer();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[VoiceDictation] DictationRecognizer unavailable.\n" + ex.Message);
            ApplyErrorUI("Dictation unavailable");
            return;
        }

        _dictationRecognizer.DictationHypothesis += OnDictationHypothesis;
        _dictationRecognizer.DictationResult += OnDictationResult;
        _dictationRecognizer.DictationComplete += OnDictationComplete;
        _dictationRecognizer.DictationError += OnDictationError;

        // Disable auto-silence timeout — only releasing V stops the recording
        _dictationRecognizer.InitialSilenceTimeoutSeconds = 4f;
        _dictationRecognizer.AutoSilenceTimeoutSeconds = 4f;
#else
        Debug.LogWarning("[VoiceDictation] Windows-only feature.");
        ApplyErrorUI("Dictation: Windows only");
#endif
    }

    // ──────────────────────────────────────
    // Recording State Transitions
    // ──────────────────────────────────────

    private void StartRecording()
    {
        if (_state == State.Recording) return;

#if UNITY_STANDALONE_WIN
        if (_dictationRecognizer == null) return;

        // Safety: kill any stuck/zombie recognizer session before starting fresh
        if (_dictationRecognizer.Status == SpeechSystemStatus.Running)
        {
            Debug.LogWarning("[VoiceDictation] ⚠ Recognizer was still running — force-recreating");
            _dictationRecognizer.DictationHypothesis -= OnDictationHypothesis;
            _dictationRecognizer.DictationResult -= OnDictationResult;
            _dictationRecognizer.DictationComplete -= OnDictationComplete;
            _dictationRecognizer.DictationError -= OnDictationError;
            _dictationRecognizer.Stop();
            _dictationRecognizer.Dispose();

            _dictationRecognizer = new DictationRecognizer();
            _dictationRecognizer.DictationHypothesis += OnDictationHypothesis;
            _dictationRecognizer.DictationResult += OnDictationResult;
            _dictationRecognizer.DictationComplete += OnDictationComplete;
            _dictationRecognizer.DictationError += OnDictationError;
        }

        _state = State.Recording;
        _pulseTime = 0f;
        _resultTimer = 0f;
        _fragments.Clear();
        _lastHypothesis = "";

        _bgPanel.color = RecordBgColor;
        _indicatorDot.color = RecordDotColor;
        _dictationText.text = "● RECORDING...";
        _dictationText.color = RecordTextColor;

        _dictationRecognizer.Start();
        Debug.Log("[VoiceDictation] ▶ Recording started");
#endif
    }

    private void StopRecording()
    {
        if (_state != State.Recording) return;

#if UNITY_STANDALONE_WIN
        if (_dictationRecognizer == null) return;

        _dictationRecognizer.Stop();
#endif

        _state = State.Processing;
        _bgPanel.color = ProcessBgColor;
        _indicatorDot.color = ProcessDotColor;

        // Build final text from fragments + last hypothesis
        string accumulated = _fragments.Count > 0 ? string.Join(" ", _fragments) : "";
        string finalText = !string.IsNullOrEmpty(accumulated)
            ? accumulated
            : _lastHypothesis;

        if (!string.IsNullOrEmpty(finalText))
        {
            _dictationText.text = $"✓ \"{finalText}\"";
            _dictationText.color = ResultTextColor;
            _resultTimer = resultDisplayDuration;

            Debug.Log($"[VoiceDictation] ■ Final result: \"{finalText}\"");

            // Pass to command parser
            if (_commandParser != null)
            {
                _commandParser.OnDictationResult(finalText);
            }
        }
        else
        {
            ApplyIdleUI();
        }
    }

    // ──────────────────────────────────────
    // Dictation Event Handlers
    // ──────────────────────────────────────

#if UNITY_STANDALONE_WIN
    private void OnDictationHypothesis(string text)
    {
        if (_state != State.Recording) return;
        _lastHypothesis = text;
        // Show fragments + current hypothesis
        string prefix = _fragments.Count > 0 ? string.Join(" ", _fragments) + " " : "";
        _dictationText.text = "● " + prefix + text;
    }

    private void OnDictationResult(string text, ConfidenceLevel confidence)
    {
        Debug.Log($"[VoiceDictation] ✓ Result (confidence: {confidence}): \"{text}\"");

        // If V is still held, accumulate fragment — auto-complete from silence
        if (_pttHeld)
        {
            if (!string.IsNullOrEmpty(text))
            {
                _fragments.Add(text);
                _lastHypothesis = "";
                _dictationText.text = "● " + string.Join(" ", _fragments);
            }
            return;
        }

        // V was released — final result
        _state = State.Processing;
        _resultTimer = resultDisplayDuration;
        _bgPanel.color = ProcessBgColor;
        _indicatorDot.color = ProcessDotColor;

        if (!string.IsNullOrEmpty(text))
        {
            _dictationText.text = $"✓ \"{text}\"";
            _dictationText.color = ResultTextColor;

            if (_commandParser != null)
            {
                _commandParser.OnDictationResult(text);
            }
        }
        else
        {
            ApplyIdleUI();
        }
    }

    private void OnDictationComplete(DictationCompletionCause cause)
    {
        Debug.Log($"[VoiceDictation] Complete — cause: {cause}");

        // V is still held — auto-complete from silence, flag restart for next frame
        if (_pttHeld)
        {
            Debug.Log("[VoiceDictation] V still held — flagging restart");
            _needsRestart = true;
            return;
        }

        // Normal stop via StopRecording — nothing to do
        if (cause == DictationCompletionCause.Complete) return;

        if (_state == State.Recording)
        {
            _state = State.Processing;
            _resultTimer = 2f;
            _bgPanel.color = ProcessBgColor;
            _indicatorDot.color = ErrorDotColor;

            _dictationText.text = cause == DictationCompletionCause.TimeoutExceeded
                ? "⚠ Timeout"
                : "⚠ Cancelled";
            _dictationText.color = ErrorTextColor;
        }
    }

    private void OnDictationError(string error, int hresult)
    {
        Debug.LogError($"[VoiceDictation] ✗ Error: {error} (0x{hresult:X8})");

        _state = State.Processing;
        _resultTimer = 2f;
        _bgPanel.color = ProcessBgColor;
        _indicatorDot.color = ErrorDotColor;
        _dictationText.text = "✗ Error";
        _dictationText.color = ErrorTextColor;
    }
#endif

    // ──────────────────────────────────────
    // UI Helpers
    // ──────────────────────────────────────

    private void ApplyIdleUI()
    {
        _state = State.Idle;
        _resultTimer = 0f;
        _bgPanel.color = IdleBgColor;
        _indicatorDot.color = IdleDotColor;
        _dictationText.text = "Hold V to speak";
        _dictationText.color = IdleTextColor;
    }

    private void ApplyErrorUI(string message)
    {
        _state = State.Idle;
        _resultTimer = 0f;
        _bgPanel.color = IdleBgColor;
        _indicatorDot.color = ErrorDotColor;
        _dictationText.text = message;
        _dictationText.color = ErrorTextColor;
    }

    // ──────────────────────────────────────
    // Command Result Display
    // ──────────────────────────────────────

    private void OnCommandParsed(VoiceCommandParser.ParseResult result)
    {
        if (result.IsStatic)
        {
            // Static phrases: cyan
            _commandText.text = $"<color=#00cccc>{result.staticCommand}</color>";
            _commandBar.color = new Color(0f, 0.1f, 0.15f, 0.5f);
        }
        else if (result.IsChessMove)
        {
            string subj = result.HasSubject
                ? $"<color=#ffaa00>{result.subject}</color>"
                : "<color=#666666>?</color>";
            string obj = result.HasObject
                ? $"<color=#ff6688>{result.obj}</color>"
                : "<color=#666666>?</color>";

            _commandText.text = $"{subj}  <color=#00ff88>move</color>  {obj}";
            _commandBar.color = new Color(0.05f, 0.05f, 0.1f, 0.5f);
        }
        else if (result.IsSpo)
        {
            // SPO: colored slots
            string subj = result.HasSubject
                ? $"<color=#ffaa00>{result.subject}</color>"
                : "<color=#666666>?</color>";
            string pred = $"<color=#00ff88>{result.predicate}</color>";
            string obj = result.HasObject
                ? $"<color=#ff6688>{result.obj}</color>"
                : "<color=#666666>?</color>";

            _commandText.text = $"{subj}  {pred}  {obj}";
            _commandBar.color = new Color(0.05f, 0.05f, 0.1f, 0.5f);
        }

        _commandText.color = new Color(1f, 1f, 1f, 1f);

        // Populate debug overlay
        if (_commandParser != null)
            ShowDebugReport(_commandParser.LastReport);
    }

    // ──────────────────────────────────────
    // Debug Overlay
    // ──────────────────────────────────────

    private void ShowDebugReport(VoiceCommandParser.DebugReport report)
    {
        // Debug report logic removed per user request
    }
}
