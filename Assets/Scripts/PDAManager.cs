using UnityEngine;
using TMPro;
using StarterAssets;
using System.Collections.Generic;
using UnityEngine.UI;

[System.Serializable]
public class PDAItemData
{
    public string title;
    public string content;
}

[System.Serializable]
public class PDACategoryData
{
    public string name;
    public List<PDAItemData> items;
}

[System.Serializable]
public class PDADatabase
{
    public List<PDACategoryData> categories;
}

public class PDAManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject pdaCanvas;
    public TextMeshProUGUI headerText;
    public TextMeshProUGUI categoryText;
    public TextMeshProUGUI contentText;

    [Header("Player References")]
    public StarterAssetsInputs inputs;
    public MonoBehaviour playerController; // FirstPersonController or similar

    [Header("Device Presentation")]
    [SerializeField] private bool renderToDevice = true;
    [SerializeField] private Vector2Int deviceTextureSize = new Vector2Int(1024, 1792);
    [SerializeField] private Vector2 deviceSize = new Vector2(0.3f, 0.52f);
    [SerializeField] private float deviceDepth = 0.035f;
    [SerializeField] private Vector3 deviceOpenLocalPosition = new Vector3(0.28f, -0.04f, 0.92f);
    [SerializeField] private Vector3 deviceClosedLocalPosition = new Vector3(0.42f, -0.62f, 0.82f);
    [SerializeField] private Vector3 deviceOpenLocalEuler = new Vector3(4f, 8f, 0f);
    [SerializeField] private Vector3 deviceClosedLocalEuler = new Vector3(24f, 18f, -7f);
    [SerializeField, Min(0.01f)] private float deviceAnimationDuration = 0.28f;
    [SerializeField, Range(0.01f, 0.2f)] private float deviceScreenInset = 0.03f;
    [SerializeField, Range(0f, 160f)] private float deviceUIPixelInset = 56f;
    [SerializeField, Range(0f, 0.2f)] private float deviceViewportMargin = 0.035f;
    [SerializeField] private Color deviceBodyColor = new Color(0.015f, 0.017f, 0.02f, 1f);
    [SerializeField] private Color deviceTrimColor = new Color(0.09f, 0.1f, 0.11f, 1f);

    private PDADatabase database;
    private int currentCategoryIndex = 0;
    private int currentItemIndex = 0;
    private bool isPDAOpen = false;
    private bool navigationAxisInUse = false;
    private Canvas pdaCanvasComponent;
    private GraphicRaycaster pdaRaycaster;
    private Camera pdaRenderCamera;
    private RenderTexture pdaRenderTexture;
    private Transform deviceRoot;
    private Material deviceBodyMaterial;
    private Material deviceTrimMaterial;
    private Material deviceScreenMaterial;
    private TextMeshProUGUI notificationText;
    private TextMeshProUGUI hintsText;
    private float deviceAnimationProgress = 0f;
    private float deviceAnimationTarget = 0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsurePDAExists()
    {
        if (GameObject.Find("ChessEnvironment") != null)
        {
            return;
        }

        if (FindObjectsByType<PDAManager>().Length > 0)
        {
            return;
        }

        var prefab = Resources.Load<GameObject>("PDA_Canvas");
        if (prefab == null)
        {
            return;
        }

        var instance = Instantiate(prefab);
        instance.name = "PDA_Canvas";
    }

    void Start()
    {
        LoadDatabase();

        if (pdaCanvas == null)
        {
            pdaCanvas = gameObject;
        }

        pdaCanvasComponent = pdaCanvas.GetComponent<Canvas>();
        pdaRaycaster = pdaCanvas.GetComponent<GraphicRaycaster>();

        if (renderToDevice)
        {
            CreateDevicePresentation();
        }

        if (pdaCanvas != null) 
        {
            SetCanvasVisible(false);
        }
        
        if (inputs == null)
        {
            inputs = FindAnyObjectByType<StarterAssetsInputs>();
            // Don't return here if inputs is null, we can still use explicit keyboard checks
        }

        if (playerController == null && inputs != null)
        {
            playerController = inputs.GetComponent("FirstPersonController") as MonoBehaviour;
        }

        // Force initial state to ensure the player can move before interacting with the PDA
        isPDAOpen = false;
        if (playerController != null)
        {
            playerController.enabled = true;
        }
        if (inputs != null)
        {
            inputs.cursorLocked = true;
            inputs.cursorInputForLook = true;
        }
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LoadDatabase()
    {
        TextAsset jsonAsset = Resources.Load<TextAsset>("PDADatabase");
        if (jsonAsset != null)
        {
            database = JsonUtility.FromJson<PDADatabase>(jsonAsset.text);
            int ordersIndex = FindCategoryIndex("Orders");
            if (ordersIndex >= 0)
            {
                currentCategoryIndex = ordersIndex;
            }
        }
        else
        {
            Debug.LogError("PDADatabase.json not found in Resources!");
        }
    }

    void Update()
    {
        UpdateDeviceAnimation();

        if (inputs == null)
        {
            inputs = FindAnyObjectByType<StarterAssetsInputs>();
            // Don't return here if inputs is null, we can still use explicit keyboard checks
        }

        bool togglePressed = false;
        Vector2 navInput = Vector2.zero;

        if (inputs != null)
        {
            togglePressed = inputs.pdaToggle;
            navInput = inputs.pdaNavigate;
            if (inputs.pdaToggle) inputs.pdaToggle = false;
        }

#if ENABLE_INPUT_SYSTEM
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.tabKey.wasPressedThisFrame) togglePressed = true;
            
            if (keyboard.upArrowKey.wasPressedThisFrame) navInput.y = 1;
            if (keyboard.downArrowKey.wasPressedThisFrame) navInput.y = -1;
            if (keyboard.rightArrowKey.wasPressedThisFrame) navInput.x = 1;
            if (keyboard.leftArrowKey.wasPressedThisFrame) navInput.x = -1;
        }
#endif

        // Toggle PDA
        if (togglePressed)
        {
            TogglePDA();
        }

        // Navigate PDA
        if (isPDAOpen && database != null && database.categories != null && database.categories.Count > 0)
        {
            if (navInput.magnitude > 0.1f)
            {
                if (!navigationAxisInUse)
                {
                    navigationAxisInUse = true;

                    if (Mathf.Abs(navInput.x) > Mathf.Abs(navInput.y))
                    {
                        // Horizontal navigation (change category)
                        if (navInput.x > 0) ChangeCategory(1);
                        else ChangeCategory(-1);
                    }
                    else
                    {
                        // Vertical navigation (change item)
                        if (navInput.y > 0) ChangeItem(-1); // Up arrow means previous item
                        else ChangeItem(1); // Down arrow means next item
                    }
                }
            }
            else
            {
                navigationAxisInUse = false;
            }
        }
    }

    void TogglePDA()
    {
        isPDAOpen = !isPDAOpen;

        if (isPDAOpen)
        {
            EnsureDevicePresentationReady();
            SetCanvasVisible(true);
            SetDeviceTarget(true);
            UpdateUI();
        }
        else
        {
            SetDeviceTarget(false);
            if (!renderToDevice)
            {
                SetCanvasVisible(false);
            }
        }

        if (playerController != null)
        {
            playerController.enabled = !isPDAOpen;
        }

        // Cursor logic
        if (isPDAOpen)
        {
            bool useOverlayFallback = !renderToDevice;
            if (inputs != null)
            {
                inputs.cursorLocked = !useOverlayFallback;
                inputs.cursorInputForLook = false;
            }
            Cursor.lockState = useOverlayFallback ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = useOverlayFallback;
        }
        else
        {
            if (inputs != null)
            {
                inputs.cursorLocked = true;
                inputs.cursorInputForLook = true;
            }
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void SetCanvasVisible(bool visible)
    {
        if (pdaCanvasComponent != null)
        {
            pdaCanvasComponent.enabled = visible;
        }

        if (pdaRaycaster != null)
        {
            pdaRaycaster.enabled = visible && !renderToDevice;
        }
    }

    private void EnsureDevicePresentationReady()
    {
        if (!renderToDevice || deviceRoot != null)
        {
            return;
        }

        if (pdaCanvas == null)
        {
            pdaCanvas = gameObject;
        }

        if (pdaCanvasComponent == null)
        {
            pdaCanvasComponent = pdaCanvas.GetComponent<Canvas>();
        }

        if (pdaRaycaster == null)
        {
            pdaRaycaster = pdaCanvas.GetComponent<GraphicRaycaster>();
        }

        CreateDevicePresentation();
    }

    private void SetDeviceTarget(bool visible)
    {
        deviceAnimationTarget = visible ? 1f : 0f;

        if (deviceRoot != null && visible)
        {
            deviceRoot.gameObject.SetActive(true);
        }
    }

    private void UpdateDeviceAnimation()
    {
        if (!renderToDevice || deviceRoot == null)
        {
            return;
        }

        float previousProgress = deviceAnimationProgress;
        deviceAnimationProgress = Mathf.MoveTowards(
            deviceAnimationProgress,
            deviceAnimationTarget,
            Time.unscaledDeltaTime / deviceAnimationDuration);

        if (Mathf.Approximately(previousProgress, deviceAnimationProgress) && deviceAnimationProgress > 0f)
        {
            PositionDevice(deviceAnimationProgress);
            return;
        }

        if (deviceAnimationProgress > 0f || deviceAnimationTarget > 0f)
        {
            if (!deviceRoot.gameObject.activeSelf)
            {
                deviceRoot.gameObject.SetActive(true);
            }

            PositionDevice(deviceAnimationProgress);
        }
        else if (deviceRoot.gameObject.activeSelf)
        {
            deviceRoot.gameObject.SetActive(false);
            SetCanvasVisible(false);
        }
    }

    private void PositionDevice(float progress)
    {
        float eased = Mathf.SmoothStep(0f, 1f, progress);
        deviceRoot.localPosition = FitDeviceInCameraView(Vector3.Lerp(deviceClosedLocalPosition, deviceOpenLocalPosition, eased));
        deviceRoot.localRotation = Quaternion.Slerp(
            Quaternion.Euler(deviceClosedLocalEuler),
            Quaternion.Euler(deviceOpenLocalEuler),
            eased);
        deviceRoot.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, eased);
    }

    private Vector3 FitDeviceInCameraView(Vector3 localPosition)
    {
        var cameraTransform = deviceRoot != null ? deviceRoot.parent : null;
        var camera = cameraTransform != null ? cameraTransform.GetComponent<Camera>() : Camera.main;
        if (camera == null || camera.orthographic)
        {
            return localPosition;
        }

        float halfHeight = deviceSize.y * 0.5f;
        float halfWidth = deviceSize.x * 0.5f;
        float minDistance = halfHeight / Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        localPosition.z = Mathf.Max(localPosition.z, minDistance + deviceViewportMargin);

        float visibleHalfHeight = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * localPosition.z;
        float visibleHalfWidth = visibleHalfHeight * camera.aspect;
        float maxX = Mathf.Max(0f, visibleHalfWidth - halfWidth - deviceViewportMargin);
        float maxY = Mathf.Max(0f, visibleHalfHeight - halfHeight - deviceViewportMargin);

        localPosition.x = Mathf.Clamp(localPosition.x, -maxX, maxX);
        localPosition.y = Mathf.Clamp(localPosition.y, -maxY, maxY);
        return localPosition;
    }

    private void CreateDevicePresentation()
    {
        var mainCamera = Camera.main;
        if (mainCamera == null || pdaCanvasComponent == null)
        {
            renderToDevice = false;
            return;
        }

        pdaRenderTexture = new RenderTexture(
            Mathf.Max(256, deviceTextureSize.x),
            Mathf.Max(256, deviceTextureSize.y),
            16,
            RenderTextureFormat.ARGB32)
        {
            name = "PDA_Device_RenderTexture",
            antiAliasing = 2
        };
        pdaRenderTexture.Create();

        var renderCameraGo = new GameObject("PDA_RenderCamera");
        renderCameraGo.transform.SetPositionAndRotation(new Vector3(10000f, 10000f, -10f), Quaternion.identity);
        pdaRenderCamera = renderCameraGo.AddComponent<Camera>();
        pdaRenderCamera.clearFlags = CameraClearFlags.SolidColor;
        pdaRenderCamera.backgroundColor = Color.black;
        pdaRenderCamera.orthographic = true;
        pdaRenderCamera.orthographicSize = 5f;
        pdaRenderCamera.nearClipPlane = 0.01f;
        pdaRenderCamera.farClipPlane = 20f;
        pdaRenderCamera.targetTexture = pdaRenderTexture;
        pdaRenderCamera.allowHDR = false;
        pdaRenderCamera.allowMSAA = true;

        pdaCanvasComponent.renderMode = RenderMode.ScreenSpaceCamera;
        pdaCanvasComponent.worldCamera = pdaRenderCamera;
        pdaCanvasComponent.planeDistance = 1f;
        pdaCanvasComponent.sortingOrder = 0;
        ConfigurePDAForDeviceTexture();

        deviceRoot = new GameObject("PDA_Device_View").transform;
        deviceRoot.SetParent(mainCamera.transform, false);
        PositionDevice(0f);
        deviceRoot.gameObject.SetActive(false);

        deviceBodyMaterial = CreateUnlitMaterial("PDA_Device_Body_Mat", deviceBodyColor);
        deviceTrimMaterial = CreateUnlitMaterial("PDA_Device_Trim_Mat", deviceTrimColor);
        deviceScreenMaterial = CreateUnlitMaterial("PDA_Device_Screen_Mat", Color.white);
        deviceScreenMaterial.mainTexture = pdaRenderTexture;
        if (deviceScreenMaterial.HasProperty("_BaseMap"))
        {
            deviceScreenMaterial.SetTexture("_BaseMap", pdaRenderTexture);
        }

        CreatePhoneBody();
        CreateScreenSurface();
        CreateDeviceDetail("PDA_Speaker", new Vector3(0f, deviceSize.y * 0.455f, -deviceDepth * 0.56f), new Vector3(deviceSize.x * 0.18f, 0.008f, 0.004f), deviceTrimMaterial);
        CreateDeviceDetail("PDA_HomeIndicator", new Vector3(0f, -deviceSize.y * 0.455f, -deviceDepth * 0.56f), new Vector3(deviceSize.x * 0.22f, 0.006f, 0.004f), deviceTrimMaterial);
    }

    private void ConfigurePDAForDeviceTexture()
    {
        if (pdaCanvas == null)
        {
            return;
        }

        var canvasRect = pdaCanvas.GetComponent<RectTransform>();
        if (canvasRect != null)
        {
            canvasRect.anchorMin = new Vector2(0.5f, 0.5f);
            canvasRect.anchorMax = new Vector2(0.5f, 0.5f);
            canvasRect.pivot = new Vector2(0.5f, 0.5f);
            canvasRect.anchoredPosition = Vector2.zero;
            canvasRect.sizeDelta = new Vector2(deviceTextureSize.x, deviceTextureSize.y);
        }

        var scaler = pdaCanvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(deviceTextureSize.x, deviceTextureSize.y);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        var panel = pdaCanvas.transform.Find("PDA_Panel") as RectTransform;
        if (panel == null && pdaCanvas.transform.childCount > 0)
        {
            panel = pdaCanvas.transform.GetChild(0) as RectTransform;
        }

        if (panel == null)
        {
            return;
        }

        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.anchoredPosition = Vector2.zero;
        panel.offsetMin = new Vector2(deviceUIPixelInset, deviceUIPixelInset);
        panel.offsetMax = new Vector2(-deviceUIPixelInset, -deviceUIPixelInset);

        ConfigurePDAVisualLayout(panel);
    }

    private void ConfigurePDAVisualLayout(RectTransform panel)
    {
        var panelImage = panel.GetComponent<Image>();
        if (panelImage != null)
        {
            panelImage.color = new Color(0.035f, 0.038f, 0.042f, 0.98f);
        }

        var statusBar = GetOrCreateImage(panel, "Notification_Bar");
        statusBar.color = new Color(0.08f, 0.095f, 0.105f, 1f);
        SetAnchoredTop(statusBar.rectTransform, 0f, 96f, 0f, 0f);

        notificationText = GetOrCreateText(statusBar.rectTransform, "Notification_Text");
        Stretch(notificationText.rectTransform, 24f, 8f, 24f, 8f);
        notificationText.fontSize = 30f;
        notificationText.alignment = TextAlignmentOptions.MidlineLeft;
        notificationText.color = new Color(0.78f, 0.88f, 0.96f, 1f);
        notificationText.fontStyle = FontStyles.Bold;

        ConfigureTextBlock(categoryText, 48f, TextAlignmentOptions.Center, new Color(0.92f, 0.97f, 1f, 1f));
        SetAnchoredTop(categoryText.rectTransform, -110f, 136f, 22f, 22f);

        var tabDivider = GetOrCreateImage(panel, "Tabs_Divider");
        tabDivider.color = new Color(0.18f, 0.22f, 0.24f, 1f);
        SetAnchoredTop(tabDivider.rectTransform, -254f, 4f, 28f, 28f);

        ConfigureTextBlock(headerText, 62f, TextAlignmentOptions.Left, Color.white);
        headerText.fontStyle = FontStyles.Bold;
        SetAnchoredTop(headerText.rectTransform, -284f, 110f, 34f, 34f);

        ConfigureTextBlock(contentText, 42f, TextAlignmentOptions.TopLeft, new Color(0.94f, 0.96f, 0.96f, 1f));
        contentText.lineSpacing = 10f;
        contentText.margin = Vector4.zero;
        contentText.enableWordWrapping = true;
        Stretch(contentText.rectTransform, 38f, 138f, 38f, 420f);

        hintsText = panel.Find("Hints_Text")?.GetComponent<TextMeshProUGUI>();
        if (hintsText != null)
        {
            ConfigureTextBlock(hintsText, 32f, TextAlignmentOptions.Center, new Color(0.62f, 0.7f, 0.74f, 1f));
            SetAnchoredBottom(hintsText.rectTransform, 0f, 92f, 22f, 22f);
            hintsText.text = "UP/DOWN ITEMS     TAB CLOSE";
        }
    }

    private void ConfigureTextBlock(TextMeshProUGUI text, float fontSize, TextAlignmentOptions alignment, Color color)
    {
        if (text == null)
        {
            return;
        }

        text.fontSize = fontSize;
        text.enableAutoSizing = false;
        text.alignment = alignment;
        text.color = color;
        text.enableWordWrapping = false;
    }

    private Image GetOrCreateImage(RectTransform parent, string name)
    {
        var existing = parent.Find(name);
        if (existing != null && existing.TryGetComponent<Image>(out var existingImage))
        {
            return existingImage;
        }

        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        return go.GetComponent<Image>();
    }

    private TextMeshProUGUI GetOrCreateText(RectTransform parent, string name)
    {
        var existing = parent.Find(name);
        if (existing != null && existing.TryGetComponent<TextMeshProUGUI>(out var existingText))
        {
            return existingText;
        }

        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<TextMeshProUGUI>();
        text.raycastTarget = false;
        if (headerText != null)
        {
            text.font = headerText.font;
            text.fontSharedMaterial = headerText.fontSharedMaterial;
        }
        return text;
    }

    private void Stretch(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private void SetAnchoredTop(RectTransform rect, float y, float height, float left, float right)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(-(left + right), height);
    }

    private void SetAnchoredBottom(RectTransform rect, float y, float height, float left, float right)
    {
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(-(left + right), height);
    }

    private Material CreateUnlitMaterial(string materialName, Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Texture");
        }

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        var material = new Material(shader) { name = materialName, color = color };
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }

        if (material.HasProperty("_Cull"))
        {
            material.SetFloat("_Cull", 0f);
        }

        return material;
    }

    private void CreatePhoneBody()
    {
        var body = new GameObject("PDA_PhoneBody", typeof(MeshFilter), typeof(MeshRenderer));
        body.transform.SetParent(deviceRoot, false);
        body.GetComponent<MeshFilter>().sharedMesh = CreateRoundedPrismMesh(
            deviceSize.x,
            deviceSize.y,
            deviceDepth,
            Mathf.Min(deviceSize.x, deviceSize.y) * 0.11f,
            8);
        body.GetComponent<MeshRenderer>().sharedMaterial = deviceBodyMaterial;
    }

    private void CreateScreenSurface()
    {
        var screen = new GameObject("PDA_Screen", typeof(MeshFilter), typeof(MeshRenderer));
        screen.transform.SetParent(deviceRoot, false);
        screen.transform.localPosition = new Vector3(0f, 0f, -deviceDepth * 0.58f);

        float renderAspect = pdaRenderTexture != null
            ? pdaRenderTexture.width / (float)pdaRenderTexture.height
            : deviceTextureSize.x / (float)deviceTextureSize.y;
        float height = deviceSize.y - (deviceScreenInset * 2f);
        float width = height * renderAspect;
        float maxWidth = deviceSize.x - (deviceScreenInset * 2f);
        if (width > maxWidth)
        {
            width = maxWidth;
            height = width / renderAspect;
        }

        var mesh = new Mesh { name = "PDA_Screen_Mesh" };
        mesh.vertices = new[]
        {
            new Vector3(-width * 0.5f, -height * 0.5f, 0f),
            new Vector3(-width * 0.5f, height * 0.5f, 0f),
            new Vector3(width * 0.5f, height * 0.5f, 0f),
            new Vector3(width * 0.5f, -height * 0.5f, 0f)
        };
        mesh.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(1f, 0f)
        };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        screen.GetComponent<MeshFilter>().sharedMesh = mesh;
        screen.GetComponent<MeshRenderer>().sharedMaterial = deviceScreenMaterial;
    }

    private void CreateDeviceDetail(string name, Vector3 localPosition, Vector3 localScale, Material material)
    {
        var detail = GameObject.CreatePrimitive(PrimitiveType.Cube);
        detail.name = name;
        detail.transform.SetParent(deviceRoot, false);
        detail.transform.localPosition = localPosition;
        detail.transform.localRotation = Quaternion.identity;
        detail.transform.localScale = localScale;
        detail.GetComponent<Renderer>().sharedMaterial = material;

        var collider = detail.GetComponent<Collider>();
        if (collider != null)
        {
            Destroy(collider);
        }
    }

    private Mesh CreateRoundedPrismMesh(float width, float height, float depth, float radius, int cornerSegments)
    {
        var outline = CreateRoundedRectangleOutline(width, height, radius, cornerSegments);
        var vertices = new List<Vector3>(outline.Count * 2 + 2);
        float frontZ = -depth * 0.5f;
        float backZ = depth * 0.5f;

        for (int i = 0; i < outline.Count; i++)
        {
            vertices.Add(new Vector3(outline[i].x, outline[i].y, frontZ));
        }

        for (int i = 0; i < outline.Count; i++)
        {
            vertices.Add(new Vector3(outline[i].x, outline[i].y, backZ));
        }

        int frontCenterIndex = vertices.Count;
        vertices.Add(new Vector3(0f, 0f, frontZ));
        int backCenterIndex = vertices.Count;
        vertices.Add(new Vector3(0f, 0f, backZ));

        var triangles = new List<int>(outline.Count * 12);
        int count = outline.Count;
        for (int i = 0; i < count; i++)
        {
            int next = (i + 1) % count;
            triangles.Add(frontCenterIndex);
            triangles.Add(i);
            triangles.Add(next);

            triangles.Add(backCenterIndex);
            triangles.Add(count + next);
            triangles.Add(count + i);

            triangles.Add(i);
            triangles.Add(count + i);
            triangles.Add(count + next);
            triangles.Add(i);
            triangles.Add(count + next);
            triangles.Add(next);
        }

        var mesh = new Mesh { name = "PDA_RoundedPhone_Mesh" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private List<Vector2> CreateRoundedRectangleOutline(float width, float height, float radius, int cornerSegments)
    {
        float halfWidth = width * 0.5f;
        float halfHeight = height * 0.5f;
        radius = Mathf.Clamp(radius, 0.001f, Mathf.Min(halfWidth, halfHeight) - 0.001f);
        cornerSegments = Mathf.Max(2, cornerSegments);

        var outline = new List<Vector2>(cornerSegments * 4);
        AddCorner(outline, new Vector2(halfWidth - radius, halfHeight - radius), radius, 90f, 0f, cornerSegments);
        AddCorner(outline, new Vector2(halfWidth - radius, -halfHeight + radius), radius, 0f, -90f, cornerSegments);
        AddCorner(outline, new Vector2(-halfWidth + radius, -halfHeight + radius), radius, -90f, -180f, cornerSegments);
        AddCorner(outline, new Vector2(-halfWidth + radius, halfHeight - radius), radius, 180f, 90f, cornerSegments);
        return outline;
    }

    private void AddCorner(List<Vector2> outline, Vector2 center, float radius, float startDegrees, float endDegrees, int segments)
    {
        for (int i = 0; i <= segments; i++)
        {
            if (outline.Count > 0 && i == 0)
            {
                continue;
            }

            float angle = Mathf.Lerp(startDegrees, endDegrees, i / (float)segments) * Mathf.Deg2Rad;
            outline.Add(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
        }
    }

    private void OnDestroy()
    {
        if (pdaRenderTexture != null)
        {
            pdaRenderTexture.Release();
            Destroy(pdaRenderTexture);
        }

        DestroyRuntimeObject(deviceBodyMaterial);
        DestroyRuntimeObject(deviceTrimMaterial);
        DestroyRuntimeObject(deviceScreenMaterial);

        if (pdaRenderCamera != null)
        {
            Destroy(pdaRenderCamera.gameObject);
        }
    }

    private void DestroyRuntimeObject(Object obj)
    {
        if (obj == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(obj);
        }
        else
        {
            DestroyImmediate(obj);
        }
    }

    void ChangeCategory(int dir)
    {
        currentCategoryIndex += dir;
        if (currentCategoryIndex < 0) currentCategoryIndex = database.categories.Count - 1;
        if (currentCategoryIndex >= database.categories.Count) currentCategoryIndex = 0;
        
        currentItemIndex = 0; // Reset item index
        UpdateUI();
    }

    void ChangeItem(int dir)
    {
        var category = database.categories[currentCategoryIndex];
        if (category.items == null || category.items.Count == 0) return;

        currentItemIndex += dir;
        if (currentItemIndex < 0) currentItemIndex = category.items.Count - 1;
        if (currentItemIndex >= category.items.Count) currentItemIndex = 0;
        
        UpdateUI();
    }

    void UpdateUI()
    {
        if (headerText == null || categoryText == null || contentText == null) return;

        if (database == null || database.categories == null || database.categories.Count == 0)
        {
            headerText.text = "No Data";
            contentText.text = "";
            return;
        }

        var category = database.categories[currentCategoryIndex];
        categoryText.text = BuildTabsText();

        if (category.items == null || category.items.Count == 0)
        {
            headerText.text = "No Items";
            contentText.text = "";
            if (notificationText != null)
            {
                notificationText.text = "09:41  |  KITCHEN PDA  |  " + category.name.ToUpperInvariant() + "  |  EMPTY";
            }
        }
        else
        {
            var item = category.items[currentItemIndex];
            headerText.text = item.title;
            contentText.text = item.content;
            if (notificationText != null)
            {
                notificationText.text = "09:41  |  KITCHEN PDA  |  " + category.name.ToUpperInvariant() + "  |  " + (currentItemIndex + 1) + "/" + category.items.Count;
            }
        }
    }

    private string BuildTabsText()
    {
        if (database == null || database.categories == null)
        {
            return "";
        }

        var orderedIndexes = GetPreferredCategoryOrder();
        var text = new System.Text.StringBuilder();
        text.Append("<size=30><color=#9db2c3>LEFT</color></size>  ");

        for (int i = 0; i < orderedIndexes.Count; i++)
        {
            int categoryIndex = orderedIndexes[i];
            string name = database.categories[categoryIndex].name.ToUpperInvariant();
            if (categoryIndex == currentCategoryIndex)
            {
                text.Append("<mark=#2b7a5aaa><color=#ffffff><b>  ");
                text.Append(name);
                text.Append("  </b></color></mark>");
            }
            else
            {
                text.Append("<color=#73808a>  ");
                text.Append(name);
                text.Append("  </color>");
            }

            if (i < orderedIndexes.Count - 1)
            {
                text.Append("   ");
            }
        }

        text.Append("  <size=30><color=#9db2c3>RIGHT</color></size>");
        text.AppendLine();
        text.Append("<size=28><color=#6f7a82>LEFT / RIGHT SWITCH TABS</color></size>");
        return text.ToString();
    }

    private List<int> GetPreferredCategoryOrder()
    {
        var indexes = new List<int>();
        AddCategoryIndex(indexes, "Orders");
        AddCategoryIndex(indexes, "Recipes");

        for (int i = 0; i < database.categories.Count; i++)
        {
            if (!indexes.Contains(i))
            {
                indexes.Add(i);
            }
        }

        return indexes;
    }

    private void AddCategoryIndex(List<int> indexes, string categoryName)
    {
        int index = FindCategoryIndex(categoryName);
        if (index >= 0 && !indexes.Contains(index))
        {
            indexes.Add(index);
        }
    }

    private int FindCategoryIndex(string categoryName)
    {
        if (database == null || database.categories == null)
        {
            return -1;
        }

        for (int i = 0; i < database.categories.Count; i++)
        {
            if (string.Equals(database.categories[i].name, categoryName, System.StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }
}
