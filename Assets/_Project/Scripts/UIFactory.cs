using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Набор функций для создания интерфейса кодом (меню, пауза)
public static class UIFactory
{
    static Font bodyFont;
    static Font boldFont;
    static Font titleFont;

    public static Font DefaultFont => BodyFont;

    public static Font BodyFont
    {
        get
        {
            if (bodyFont == null) bodyFont = LoadFont("Menu/MenuBody");
            return bodyFont;
        }
    }

    public static Font BoldFont
    {
        get
        {
            if (boldFont == null) boldFont = LoadFont("Menu/MenuBodyBold");
            return boldFont;
        }
    }

    public static Font TitleFont
    {
        get
        {
            if (titleFont == null) titleFont = LoadFont("Menu/MenuTitle");
            return titleFont;
        }
    }

    static Font LoadFont(string path)
    {
        var loaded = Resources.Load<Font>(path);
        return loaded != null ? loaded : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    public static Canvas CreateCanvas(string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    // Нужен для работы кнопок. С новым Input System используется InputSystemUIInputModule.
    public static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem));
        var module = go.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();
    }

    public static RectTransform CreateRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // Размещает элемент по долям родителя (0..1)
    public static void Place(RectTransform rt, float x0, float y0, float x1, float y1)
    {
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public static Image CreateImage(Transform parent, string name, Color color)
    {
        var rt = CreateRect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static Text CreateText(Transform parent, string name, string content, int fontSize, Color color,
        TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
    {
        var rt = CreateRect(name, parent);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = DefaultFont;
        t.text = content;
        var outline = t.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.82f);
        outline.effectDistance = new Vector2(1.2f, -1.2f);
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = anchor;
        t.fontStyle = style;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    // Кнопка в виде текста с подчёркиванием при наведении
    public static Button CreateButton(Transform parent, string label, int fontSize, UnityAction onClick,
        bool leftAligned = true, float layoutHeight = 0f)
    {
        var t = CreateText(parent, "Btn_" + label, label, fontSize, Color.white,
            leftAligned ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
        t.font = BoldFont;
        t.raycastTarget = true;

        var b = t.gameObject.AddComponent<Button>();
        b.targetGraphic = t;
        b.transition = Selectable.Transition.ColorTint;

        var colors = b.colors;
        colors.normalColor = new Color(0.72f, 0.80f, 0.88f, 1f);
        colors.highlightedColor = new Color(1f, 0.82f, 0.50f, 1f);
        colors.selectedColor = new Color(1f, 0.82f, 0.50f, 1f);
        colors.pressedColor = new Color(1f, 0.65f, 0.30f, 1f);
        colors.disabledColor = new Color(0.4f, 0.45f, 0.5f, 0.5f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.12f;
        b.colors = colors;

        if (onClick != null) b.onClick.AddListener(onClick);

        if (layoutHeight > 0f)
        {
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = layoutHeight;
            le.minHeight = layoutHeight;
        }

        var fitter = t.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
        t.gameObject.AddComponent<MenuItemFX>();
        return b;
    }

    public static InputField CreateInputField(Transform parent, string placeholder, int fontSize, int charLimit)
    {
        var rt = CreateRect("InputField", parent);
        var bg = rt.gameObject.AddComponent<Image>();
        bg.color = new Color(0.04f, 0.07f, 0.10f, 0.75f);
        bg.raycastTarget = true;

        var input = rt.gameObject.AddComponent<InputField>();

        var text = CreateText(rt, "Text", "", fontSize, new Color(0.9f, 0.95f, 1f), TextAnchor.MiddleLeft);
        Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(18f, 0f);
        text.rectTransform.offsetMax = new Vector2(-18f, 0f);
        text.supportRichText = false;

        var ph = CreateText(rt, "Placeholder", placeholder, fontSize, new Color(0.5f, 0.6f, 0.7f, 0.8f),
            TextAnchor.MiddleLeft, FontStyle.Italic);
        Stretch(ph.rectTransform);
        ph.rectTransform.offsetMin = new Vector2(18f, 0f);
        ph.rectTransform.offsetMax = new Vector2(-18f, 0f);

        input.targetGraphic = bg;
        input.textComponent = text;
        input.placeholder = ph;
        input.characterLimit = charLimit;

        // Код всегда вводится заглавными буквами
        input.onValueChanged.AddListener(v =>
        {
            string up = v.ToUpperInvariant();
            if (up != v) input.text = up;
        });
        return input;
    }
}
