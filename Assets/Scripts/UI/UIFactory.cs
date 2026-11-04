using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Static helpers for building the runtime uGUI shell entirely in code (Canvas, panels,
/// labels, buttons, rows, sliders, toggles) so no scene/prefab authoring is required.
/// Centralizes the builtin-font fetch and the POC's placeholder visual style
/// (semi-transparent dark panels, white text, flat-color buttons).
/// </summary>
public static class UIFactory
{
    /// <summary>Background tint used for panel chrome.</summary>
    public static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.75f);

    /// <summary>Background tint used for buttons and simple controls.</summary>
    public static readonly Color ControlColor = new Color(0.25f, 0.25f, 0.3f, 0.9f);

    private static Font builtinFont;

    /// <summary>
    /// Legacy uGUI builtin font shared by every Text this factory creates. Placeholder —
    /// swap for TextMeshPro once the TMP Essentials import is acceptable for this project.
    /// </summary>
    public static Font BuiltinFont
    {
        get
        {
            if (builtinFont == null)
                builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return builtinFont;
        }
    }

    /// <summary>
    /// Creates a full-screen ScreenSpaceOverlay Canvas (1920x1080 reference resolution,
    /// scaled to match width or height) with a CanvasScaler and GraphicRaycaster, parented
    /// under <paramref name="parent"/> if given. Also ensures a scene EventSystem exists
    /// so Button/Slider/Toggle input works.
    /// </summary>
    public static Canvas CreateCanvas(string name, Transform parent = null)
    {
        var go = new GameObject(name, typeof(RectTransform));
        if (parent != null) go.transform.SetParent(parent, false);

        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        go.AddComponent<GraphicRaycaster>();

        EnsureEventSystem();

        return canvas;
    }

    /// <summary>
    /// Ensures exactly one EventSystem exists in the scene, wired with an
    /// <see cref="InputSystemUIInputModule"/> so UI input flows through the new Input
    /// System. The module self-assigns its default UI actions the first time it's
    /// enabled, so no PlayerInput asset or manual action wiring is needed.
    /// </summary>
    public static void EnsureEventSystem()
    {
        if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;

        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<InputSystemUIInputModule>();
    }

    /// <summary>
    /// Creates a rectangular panel centered within <paramref name="parent"/>: an Image
    /// background plus a top-to-bottom VerticalLayoutGroup so children stack automatically.
    /// </summary>
    public static GameObject CreatePanel(Transform parent, string name, Vector2 anchoredPosition, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        var image = go.AddComponent<Image>();
        image.color = PanelColor;

        var layout = go.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(16, 16, 16, 16);
        layout.spacing = 6f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        return go;
    }

    /// <summary>Creates a horizontal row container, useful for label+control pairs.</summary>
    public static GameObject CreateRow(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var layout = go.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        return go;
    }

    /// <summary>Creates a plain white label using the shared builtin font.</summary>
    public static Text CreateLabel(Transform parent, string text, int fontSize = 18)
    {
        var go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var label = go.AddComponent<Text>();
        label.font = BuiltinFont;
        label.fontSize = fontSize;
        label.color = Color.white;
        label.text = text;
        label.alignment = TextAnchor.MiddleLeft;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Truncate;

        return label;
    }

    /// <summary>Creates a clickable Button with a centered text label wired to <paramref name="onClick"/>.</summary>
    public static Button CreateButton(Transform parent, string label, Action onClick, float height = 40f)
    {
        var go = new GameObject($"Button_{label}", typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var layoutElement = go.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = height;

        var image = go.AddComponent<Image>();
        image.color = ControlColor;

        var button = go.AddComponent<Button>();
        button.targetGraphic = image;

        Text text = CreateLabel(go.transform, label, 18);
        text.alignment = TextAnchor.MiddleCenter;
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        if (onClick != null)
            button.onClick.AddListener(() => onClick());

        return button;
    }

    /// <summary>Creates a standard background/fill/handle Slider in [0, 1], wired to <paramref name="onValueChanged"/>.</summary>
    public static Slider CreateSlider(Transform parent, float initialValue01, Action<float> onValueChanged)
    {
        var go = new GameObject("Slider", typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var layoutElement = go.AddComponent<LayoutElement>();
        layoutElement.preferredWidth = 160f;
        layoutElement.preferredHeight = 20f;

        var slider = go.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.direction = Slider.Direction.LeftToRight;

        var background = new GameObject("Background", typeof(RectTransform));
        background.transform.SetParent(go.transform, false);
        StretchFull(background.GetComponent<RectTransform>());
        var backgroundImage = background.AddComponent<Image>();
        backgroundImage.color = new Color(1f, 1f, 1f, 0.15f);

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(go.transform, false);
        StretchFull(fillArea.GetComponent<RectTransform>());

        var fill = new GameObject("Fill", typeof(RectTransform));
        fill.transform.SetParent(fillArea.transform, false);
        var fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.sizeDelta = new Vector2(10f, 0f);
        var fillImage = fill.AddComponent<Image>();
        fillImage.color = Color.white;

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(go.transform, false);
        StretchFull(handleArea.GetComponent<RectTransform>());

        var handle = new GameObject("Handle", typeof(RectTransform));
        handle.transform.SetParent(handleArea.transform, false);
        var handleRect = handle.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(16f, 0f);
        var handleImage = handle.AddComponent<Image>();
        handleImage.color = Color.white;

        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImage;
        slider.SetValueWithoutNotify(initialValue01);

        if (onValueChanged != null)
            slider.onValueChanged.AddListener(value => onValueChanged(value));

        return slider;
    }

    /// <summary>Creates a standard background/checkmark Toggle, wired to <paramref name="onValueChanged"/>.</summary>
    public static Toggle CreateToggle(Transform parent, bool initialValue, Action<bool> onValueChanged)
    {
        var go = new GameObject("Toggle", typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var layoutElement = go.AddComponent<LayoutElement>();
        layoutElement.preferredWidth = 24f;
        layoutElement.preferredHeight = 24f;

        var toggle = go.AddComponent<Toggle>();

        var background = new GameObject("Background", typeof(RectTransform));
        background.transform.SetParent(go.transform, false);
        StretchFull(background.GetComponent<RectTransform>());
        var backgroundImage = background.AddComponent<Image>();
        backgroundImage.color = new Color(1f, 1f, 1f, 0.15f);

        var checkmark = new GameObject("Checkmark", typeof(RectTransform));
        checkmark.transform.SetParent(background.transform, false);
        var checkmarkRect = checkmark.GetComponent<RectTransform>();
        checkmarkRect.anchorMin = new Vector2(0.15f, 0.15f);
        checkmarkRect.anchorMax = new Vector2(0.85f, 0.85f);
        checkmarkRect.offsetMin = Vector2.zero;
        checkmarkRect.offsetMax = Vector2.zero;
        var checkmarkImage = checkmark.AddComponent<Image>();
        checkmarkImage.color = Color.white;

        toggle.targetGraphic = backgroundImage;
        toggle.graphic = checkmarkImage;
        toggle.SetIsOnWithoutNotify(initialValue);

        if (onValueChanged != null)
            toggle.onValueChanged.AddListener(value => onValueChanged(value));

        return toggle;
    }

    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
