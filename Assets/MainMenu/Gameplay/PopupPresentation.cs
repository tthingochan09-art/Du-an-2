using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static IronDepthInterface;

internal static class PopupPresentation
{
    internal static readonly Color32 Ash = new(218, 228, 232, 255);
    private static readonly Color32 Backdrop = new(0, 0, 0, 100);
    private static readonly Color32 PanelBackground = new(0, 0, 0, 150);
    internal static readonly Color32 ContentBackground = new(0, 0, 0, 95);

    internal static void Widen(Transform content)
    {
        if (content == null) return;
        Vector3 scale = content.localScale;
        scale.x *= 1.08f;
        content.localScale = scale;
    }

    internal static void PreparePauseSettings(GameObject settings)
    {
        var content = settings?.transform.Find("PauseSettingsContent");
        if (content == null) return;
        Widen(content);
        var categories = content.Find("CategoryPanel");
        if (categories != null)
            categories.gameObject.SetActive(true);
    }

    internal static GameObject BuildPause(Transform canvas, GameObject settings, System.Action<GameObject> open,
        System.Action resume, System.Action mainMenu, System.Action restart)
    {
        var center = Vector2.one * .5f;
        var shade = Frame(canvas, "PausePanel", Vector2.zero, center, Vector2.zero, Vector2.zero,
            Backdrop);
        shade.anchorMax = Vector2.one;
        shade.GetComponent<Image>().raycastTarget = true;
        shade.gameObject.SetActive(false);

        var card = Frame(shade, "PauseContent", center, center, Vector2.zero, new Vector2(620, 650),
            PanelBackground);
        Widen(card);
        var title = Label(card, "GAME PAUSED", 65, -55, 490, 104, 45, Color.white, TextAlignmentOptions.Top);
        title.fontStyle = FontStyles.Bold;
        title.textWrappingMode = TextWrappingModes.Normal;
        title.overflowMode = TextOverflowModes.Truncate;

        AddButton("RESUME", -227.5f, 65, resume);
        if (settings != null)
        {
            PreparePauseSettings(settings);
            AddButton("SETTINGS", -327.5f, 65, () => open(settings));
            foreach (var button in settings.GetComponentsInChildren<Button>(true))
                if (button.name == "PauseSettingsBackButton")
                    button.onClick.AddListener(() => open(shade.gameObject));
            settings.SetActive(false);
        }
        AddButton("MAIN MENU", -427.5f, 65, mainMenu);
        AddButton("RESTART MISSION", -528, 56, restart, true);
        Label(card, "Press ESC to resume", 110, -601, 400, 34, 20,
            new Color32(205, 213, 215, 220), TextAlignmentOptions.Center);
        return shade.gameObject;

        void AddButton(string caption, float top, float height, System.Action action, bool secondary = false)
        {
            var button = Button(card, caption, 100, top, 420, height, action);
            button.image.color = secondary ? new Color32(34, 54, 59, 255) : new Color32(0, 0, 0, 195);
            var colors = button.colors;
            colors.highlightedColor = new Color32(52, 74, 83, 255);
            colors.pressedColor = new Color32(27, 43, 51, 255);
            button.colors = colors;
            // Keep the normal black background and use a separate tint for interaction.
            var highlight = Frame(button.transform, "Interaction tint", Vector2.zero, center, Vector2.zero, Vector2.zero);
            highlight.anchorMax = Vector2.one;
            highlight.SetAsFirstSibling();
            var tint = highlight.GetComponent<Image>();
            tint.color = Color.white;
            button.targetGraphic = tint;
            colors.normalColor = Color.clear;
            button.colors = colors;
            tint.canvasRenderer.SetColor(Color.clear);
            var label = button.GetComponentInChildren<TMP_Text>();
            label.color = Color.white;
            label.fontStyle = FontStyles.Bold;
            label.fontSize = secondary ? 21 : 25;
        }
    }

    internal static readonly Color32 SetupButtonColor = new(0, 0, 0, 195);
    internal static readonly Color32 SetupSelectedColor = new(52, 74, 83, 255);
    private static readonly Color32 SetupStartColor = new(34, 54, 59, 255);

    internal static void StyleSetup(RectTransform card, TMP_Text heading,
        Button[] choices, Button start = null)
    {
        Dress(card, "SignalRule");
        heading.fontSize = 40;
        heading.fontStyle = FontStyles.Bold;
        heading.color = Color.white;
        heading.alignment = TextAlignmentOptions.Center;
        heading.textWrappingMode = TextWrappingModes.Normal;
        heading.overflowMode = TextOverflowModes.Truncate;
        foreach (var choice in choices) StyleSetupButton(choice, SetupButtonColor);
        if (start != null) StyleSetupButton(start, SetupStartColor);
    }

    private static void StyleSetupButton(Button button, Color32 background)
    {
        button.image.color = background;
        var colors = button.colors;
        colors.highlightedColor = new Color32(220, 237, 243, 255);
        colors.pressedColor = new Color32(167, 189, 197, 255);
        button.colors = colors;
        var label = button.GetComponentInChildren<TMP_Text>(true);
        label.color = Color.white;
        label.fontSize = 23;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 19;
        label.fontSizeMax = 23;
        label.overflowMode = TextOverflowModes.Truncate;
    }

    internal static void Dress(RectTransform card, string rail = "Signal rail")
    {
        card.GetComponent<Image>().color = PanelBackground;
        if (card.parent.TryGetComponent(out Image backdrop)) backdrop.color = Backdrop;
        var line = card.Find(rail) ?? card.Find("Signal rail");
        if (line != null) line.gameObject.SetActive(false);
    }

    internal static void Title(TMP_Text text)
    {
        text.fontSize = 32;
        text.fontStyle |= FontStyles.Bold;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Truncate;
    }

    internal static void Copy(TMP_Text text)
    {
        text.fontSize = 18;
        text.color = Ash;
        text.lineSpacing = 8;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Masking;
    }

    internal static void BoundLabels(Transform area)
    {
        foreach (var button in area.GetComponentsInChildren<Button>(true))
        {
            button.image.color = button.name == "CLOSE" ? SetupStartColor : SetupButtonColor;
            var colors = button.colors;
            colors.highlightedColor = new Color32(220, 237, 243, 255);
            colors.pressedColor = new Color32(167, 189, 197, 255);
            button.colors = colors;
        }
        foreach (var text in area.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.GetComponentInParent<Button>(true) != null)
            {
                text.alignment = TextAlignmentOptions.Center;
                text.color = Color.white;
                text.fontStyle |= FontStyles.Bold;
                text.enableAutoSizing = true;
                text.fontSizeMax = text.fontSize;
                text.fontSizeMin = Mathf.Min(text.fontSize, 15);
                text.margin = new Vector4(6, 1, 6, 1);
            }
            text.textWrappingMode = TextWrappingModes.Normal;
            if (text.overflowMode == TextOverflowModes.Overflow)
                text.overflowMode = TextOverflowModes.Truncate;
            text.raycastTarget = false;
        }
    }

    internal static void Place(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
    }

    internal static void FitButton(Button button, float x, float y, float w, float h)
    {
        Place((RectTransform)button.transform, x, y, w, h);
        var label = button.GetComponentInChildren<TMP_Text>(true).rectTransform;
        label.anchorMin = Vector2.zero;
        label.anchorMax = Vector2.one;
        label.offsetMin = label.offsetMax = Vector2.zero;
    }

    internal static void PolishTerminal(GameObject panel)
    {
        var card = (RectTransform)panel.transform.Find("TerminalHousing");
        if (card == null) return;
        const float width = 592;
        const float margin = 28;
        const float inner = width - 2 * margin;
        const float keyWidth = (inner - 8) / 3;
        card.sizeDelta = new Vector2(width, 641);
        Widen(card);
        Dress(card, "Power strip");
        Place((RectTransform)card.Find("Corporation"), margin, 19, inner, 24);
        var title = card.Find("Title").GetComponent<TMP_Text>();
        Title(title);
        Place(title.rectTransform, margin, 48, inner, 48);
        var readout = (RectTransform)card.Find("Readout");
        readout.GetComponent<Image>().color = ContentBackground;
        Place(readout, margin, 105, inner, 113);
        Place((RectTransform)readout.Find("Status"), 12, 9, inner - 24, 45);
        Place((RectTransform)readout.Find("Digits"), 12, 54, inner - 24, 52);
        foreach (var button in card.GetComponentsInChildren<Button>(true))
        {
            if (button.name == "CLOSE")
            {
                FitButton(button, (width - 156) * .5f, 583, 156, 44);
            }
            else if (button.name == "HINT") FitButton(button, margin, 447, 132, 44);
            else if (button.name == "ENTER") FitButton(button, margin + 143, 447, inner - 143, 44);
            else
            {
                var p = ((RectTransform)button.transform).anchoredPosition;
                int column = Mathf.RoundToInt((p.x - 24) / 140);
                int row = Mathf.RoundToInt((-p.y - 236) / 55);
                FitButton(button, margin + column * (keyWidth + 4), 233 + row * 52, keyWidth, 44);
            }
        }
        var hint = card.Find("HintText").GetComponent<TMP_Text>();
        Copy(hint);
        hint.fontSize = 17;
        Place(hint.rectTransform, margin, 502, inner, 72);
        BoundLabels(card);
    }
}

internal sealed class ForestFieldLayout : MonoBehaviour
{
    private const float Width = 800;
    private const float Margin = 28;
    private const float Inner = Width - 2 * Margin;
    private RectTransform card, area, content, switches;
    private TMP_Text title, body, hint;
    private Button close, hintButton;
    private ScrollRect scroll;

    internal void Configure(TMP_Text heading, TMP_Text copy, TMP_Text hintText, RectTransform generator)
    {
        title = heading;
        body = copy;
        hint = hintText;
        switches = generator;
        card = (RectTransform)heading.transform.parent;
        PopupPresentation.Widen(card);
        close = card.Find("CLOSE").GetComponent<Button>();
        hintButton = card.Find("HINT").GetComponent<Button>();
        PopupPresentation.Dress(card, "AmberRule");
        PopupPresentation.Place((RectTransform)card.Find("Department"), Margin, 17, Inner, 24);
        PopupPresentation.Title(title);
        PopupPresentation.Copy(body);
        body.fontSize = 20;
        if (hint != null)
        {
            PopupPresentation.Copy(hint);
            hint.fontSize = 20;
        }
        area = Frame(card, "Reading area", Vector2.up, Vector2.up, Vector2.zero, Vector2.zero, PopupPresentation.ContentBackground);
        area.GetComponent<Image>().raycastTarget = true;
        area.gameObject.AddComponent<RectMask2D>();
        content = Rect(area, "Content", Vector2.up, Vector2.up, Vector2.zero, new Vector2(Inner, 1));
        body.transform.SetParent(content, false);
        if (hint != null) hint.transform.SetParent(content, false);
        scroll = area.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = area;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = false;
        scroll.scrollSensitivity = 32;

        foreach (var button in switches.GetComponentsInChildren<Button>(true))
        {
            var p = ((RectTransform)button.transform).anchoredPosition;
            if (button.name == "RESET") PopupPresentation.FitButton(button, (Inner - 140) * .5f, 151, 140, 44);
            else PopupPresentation.FitButton(button, p.x < 1 ? 0 : Inner * .5f + 5, -p.y, Inner * .5f - 5, 44);
        }
        PopupPresentation.BoundLabels(card);
        close.transform.SetAsLastSibling();
        hintButton.transform.SetAsLastSibling();
    }

    private void OnEnable() { GameLanguage.Changed += RefreshLocale; Refresh(true); }
    private void OnDisable() => GameLanguage.Changed -= RefreshLocale;
    private void OnRectTransformDimensionsChange() => Refresh(false);
    private void RefreshLocale() => Refresh(false);

    internal void Refresh(bool reset)
    {
        if (card == null || !isActiveAndEnabled) return;
        bool generator = switches.gameObject.activeSelf;
        float titleHeight = Mathf.Max(39, Measure(title));
        float top = 48 + titleHeight + 14;
        float bodyHeight = Mathf.Max(24, Measure(body));
        float hintHeight = hint != null && !string.IsNullOrEmpty(hint.text) ? Measure(hint) + 12 : 0;
        float contentHeight = bodyHeight + hintHeight;
        float footer = 76;
        float controls = generator ? 209 : 0;
        float maxHeight = Mathf.Min(740, Mathf.Max(380, ((RectTransform)transform).rect.height * .75f));
        float visible = Mathf.Min(contentHeight, Mathf.Max(40, maxHeight - top - controls - footer));
        card.sizeDelta = new Vector2(Width, top + visible + controls + footer);
        PopupPresentation.Place(title.rectTransform, Margin, 48, Inner, titleHeight);
        PopupPresentation.Place(area, Margin, top, Inner, visible);
        PopupPresentation.Place(body.rectTransform, 0, 0, Inner, bodyHeight);
        if (hint != null) PopupPresentation.Place(hint.rectTransform, 0, bodyHeight + 8, Inner, Mathf.Max(1, hintHeight - 8));
        content.sizeDelta = new Vector2(Inner, contentHeight);
        if (generator) PopupPresentation.Place(switches, Margin, top + visible + 12, Inner, 195);
        float footerTop = top + visible + controls + 17;
        PopupPresentation.FitButton(close, (Width - 156) * .5f, footerTop, 156, 44);
        PopupPresentation.FitButton(hintButton, Margin, footerTop, 134, 44);
        scroll.StopMovement();
        content.anchoredPosition = new Vector2(0, reset ? 0 : Mathf.Clamp(content.anchoredPosition.y, 0, Mathf.Max(0, contentHeight - visible)));
    }

    private static float Measure(TMP_Text text) => Mathf.Ceil(text.GetPreferredValues(text.text, Inner, Mathf.Infinity).y) + 5;
}
