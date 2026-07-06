using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class InteractionMenuController : MonoBehaviour
{
    public static InteractionMenuController Instance { get; private set; }

    [Header("Settings")]
    public Color normalColor = new Color(0, 0, 0, 0.6f);
    public Color highlightColor = new Color(0.2f, 0.6f, 1f, 0.9f);
    public Color textColor = Color.white;
    public float secondaryMenuOffset = 210f;

    private Canvas _canvas;
    
    // Primary Menu
    private GameObject _menuRoot;
    private readonly List<MenuRow> _rows = new();
    private int _selectedIndex = 0;
    private RadialMenuOption[] _currentOptions;

    // Secondary Menu
    private GameObject _secondaryMenuRoot;
    private readonly List<MenuRow> _secondaryRows = new();
    private int _secondarySelectedIndex = 0;
    private RadialMenuOption[] _currentSecondaryOptions;
    private bool _isSecondaryActive = false;

    private class MenuRow
    {
        public GameObject Root;
        public Image Background;
        public Text Label;
        public RadialMenuOption Option;
    }

    public struct SilentUpdateSettings
    {
        public bool MaintainSelection;
        public bool PreventFlicker;
    }

    private void Awake()
    {
        Instance = this;
        CreateCanvas();
        CloseMenu();
    }

    private void Update()
    {
        if (!IsOpen) return;

        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
        {
            if (_isSecondaryActive)
            {
                CloseSecondaryMenu();
            }
            return;
        }

        if (Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                if (_isSecondaryActive)
                {
                    if (scroll < 0) _secondarySelectedIndex++; else _secondarySelectedIndex--;
                    if (_secondarySelectedIndex < 0) _secondarySelectedIndex = _secondaryRows.Count - 1;
                    if (_secondarySelectedIndex >= _secondaryRows.Count) _secondarySelectedIndex = 0;
                    UpdateHighlight();
                }
                else
                {
                    if (scroll < 0) _selectedIndex++; else _selectedIndex--;
                    if (_selectedIndex < 0) _selectedIndex = _rows.Count - 1;
                    if (_selectedIndex >= _rows.Count) _selectedIndex = 0;
                    UpdateHighlight();
                }
            }
        }
    }

    public bool IsOpen => _menuRoot != null && _menuRoot.activeSelf;

    public void OpenMenu(RadialMenuOption[] options)
    {
        if (options == null || options.Length == 0) return;

        _currentOptions = options;
        BuildList(options, _rows, _menuRoot);
        
        _selectedIndex = 0;
        _isSecondaryActive = false;
        if (_secondaryMenuRoot != null) _secondaryMenuRoot.SetActive(false);
        
        UpdateHighlight();
        _menuRoot.SetActive(true);
    }

    public void CloseMenu()
    {
        if (_menuRoot != null) _menuRoot.SetActive(false);
        if (_secondaryMenuRoot != null) _secondaryMenuRoot.SetActive(false);
        
        _currentOptions = null;
        _currentSecondaryOptions = null;
        _selectedIndex = -1;
        _secondarySelectedIndex = -1;
        _isSecondaryActive = false;
    }

    private void CloseSecondaryMenu()
    {
        _isSecondaryActive = false;
        if (_secondaryMenuRoot != null) _secondaryMenuRoot.SetActive(false);
        _currentSecondaryOptions = null;
        UpdateHighlight();
    }

    private void OpenSecondaryMenu(RadialMenuOption[] subOptions)
    {
        if (subOptions == null || subOptions.Length == 0) return;

        _isSecondaryActive = true;
        _currentSecondaryOptions = subOptions;
        BuildList(subOptions, _secondaryRows, _secondaryMenuRoot);
        _secondarySelectedIndex = 0;
        _secondaryMenuRoot.SetActive(true);
        UpdateHighlight();
    }

    public void SilentUpdateOptions(List<RadialMenuOption> optionsList, SilentUpdateSettings silentOptions)
    {
        var options = optionsList.ToArray();
        if (options == null || _rows == null) return;
        _currentOptions = options;

        if (silentOptions.PreventFlicker)
        {
            for (int i = 0; i < _rows.Count && i < options.Length; i++)
            {
                _rows[i].Option = options[i];
                bool hasSub = options[i].SubOptions != null && options[i].SubOptions.Length > 0;
                _rows[i].Label.text = hasSub ? options[i].DisplayName + " >" : options[i].DisplayName;
            }

            if (_isSecondaryActive && _selectedIndex >= 0 && _selectedIndex < options.Length)
            {
                var newSub = options[_selectedIndex].SubOptions;
                if (newSub != null && _currentSecondaryOptions != null && newSub.Length == _currentSecondaryOptions.Length)
                {
                    _currentSecondaryOptions = newSub;
                    for (int i = 0; i < _secondaryRows.Count && i < newSub.Length; i++)
                    {
                        _secondaryRows[i].Option = newSub[i];
                        _secondaryRows[i].Label.text = newSub[i].DisplayName;
                    }
                }
                else
                {
                    if (newSub == null || newSub.Length == 0)
                    {
                        CloseSecondaryMenu();
                    }
                    else
                    {
                        OpenSecondaryMenu(newSub);
                    }
                }
            }
        }
        else
        {
            BuildList(options, _rows, _menuRoot);
            if (!silentOptions.MaintainSelection) _selectedIndex = 0;
            if (_isSecondaryActive && _selectedIndex >= 0 && _selectedIndex < options.Length)
            {
                OpenSecondaryMenu(options[_selectedIndex].SubOptions);
            }
            UpdateHighlight();
        }
    }

    public void SilentUpdateOptions(RadialMenuOption[] options)
    {
        SilentUpdateOptions(new List<RadialMenuOption>(options), new SilentUpdateSettings { PreventFlicker = true, MaintainSelection = true });
    }

    public void SelectCurrent()
    {
        if (!IsOpen) return;

        if (_isSecondaryActive)
        {
            if (_secondarySelectedIndex < 0 || _secondarySelectedIndex >= _secondaryRows.Count) return;
            var action = _secondaryRows[_secondarySelectedIndex].Option.OnSelect;
            CloseMenu();
            action?.Invoke();
        }
        else
        {
            if (_selectedIndex < 0 || _selectedIndex >= _rows.Count) return;
            var opt = _rows[_selectedIndex].Option;
            
            if (opt.SubOptions != null && opt.SubOptions.Length > 0)
            {
                OpenSecondaryMenu(opt.SubOptions);
            }
            else
            {
                var action = opt.OnSelect;
                CloseMenu();
                action?.Invoke();
            }
        }
    }

    private void UpdateHighlight()
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            if (_isSecondaryActive)
                _rows[i].Background.color = (i == _selectedIndex) ? highlightColor * 0.7f : normalColor;
            else
                _rows[i].Background.color = (i == _selectedIndex) ? highlightColor : normalColor;
        }

        if (_isSecondaryActive)
        {
            for (int i = 0; i < _secondaryRows.Count; i++)
            {
                _secondaryRows[i].Background.color = (i == _secondarySelectedIndex) ? highlightColor : normalColor;
            }
        }
    }

    private void BuildList(RadialMenuOption[] options, List<MenuRow> rowList, GameObject root)
    {
        foreach (var row in rowList)
        {
            Destroy(row.Root);
        }
        rowList.Clear();

        for (int i = 0; i < options.Length; i++)
        {
            var rowGo = new GameObject($"Row_{i}", typeof(RectTransform));
            rowGo.transform.SetParent(root.transform, false);
            
            var img = rowGo.AddComponent<Image>();
            img.color = normalColor;

            var layout = rowGo.AddComponent<LayoutElement>();
            layout.minWidth = 200f;
            layout.minHeight = 40f;

            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(rowGo.transform, false);
            var txt = labelGo.AddComponent<Text>();
            
            bool hasSub = options[i].SubOptions != null && options[i].SubOptions.Length > 0;
            txt.text = hasSub ? options[i].DisplayName + " >" : options[i].DisplayName;
            
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = textColor;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 20;

            var labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;

            rowList.Add(new MenuRow
            {
                Root = rowGo,
                Background = img,
                Label = txt,
                Option = options[i]
            });
        }
    }

    private void CreateCanvas()
    {
        var canvasGo = new GameObject("InteractionMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        _canvas = canvasGo.GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 2000;

        _menuRoot = CreateMenuRoot("MenuRoot", Vector2.zero);
        _menuRoot.transform.SetParent(canvasGo.transform, false);

        _secondaryMenuRoot = CreateMenuRoot("SecondaryMenuRoot", new Vector2(secondaryMenuOffset, 0));
        _secondaryMenuRoot.transform.SetParent(canvasGo.transform, false);
        _secondaryMenuRoot.SetActive(false);
    }

    private GameObject CreateMenuRoot(string name, Vector2 anchoredPos)
    {
        var root = new GameObject(name, typeof(RectTransform));
        var rootRt = root.GetComponent<RectTransform>();
        
        rootRt.anchoredPosition = anchoredPos;
        rootRt.anchorMin = new Vector2(0.5f, 0.5f);
        rootRt.anchorMax = new Vector2(0.5f, 0.5f);
        rootRt.pivot = new Vector2(0.5f, 0.5f);

        var vlg = root.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlHeight = true;
        vlg.childControlWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.childForceExpandWidth = false;
        vlg.spacing = 5f;

        var csf = root.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        return root;
    }
}
