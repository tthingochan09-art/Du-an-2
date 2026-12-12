using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameLanguage
{
    public const string English = "en";
    public const string Vietnamese = "vi";
    private const string LocaleKey = "GameLocale";
    private static readonly Dictionary<TMP_Text, string> Sources = new();
    private static readonly Dictionary<TMP_Dropdown, string[]> DropdownSources = new();
    private static readonly Dictionary<TMP_Text, WorldTextStyle> WorldTextStyles = new();
    private static Regex phrasePattern;
    private static Dictionary<string, string> translations;
    public static event Action Changed;

    // The legacy dropdown was ordered Vietnamese, English. New profiles start in English.
    public static string Current => PlayerPrefs.GetString(LocaleKey,
        PlayerPrefs.HasKey(InterfaceSettings.LanguageKey) && PlayerPrefs.GetInt(InterfaceSettings.LanguageKey) == 0
            ? Vietnamese : English) == Vietnamese ? Vietnamese : English;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Initialize()
    {
        Sources.Clear();
        DropdownSources.Clear();
        WorldTextStyles.Clear();
        translations = null;
        phrasePattern = null;
        Changed = null;
        SceneManager.sceneLoaded -= CaptureScene;
        SceneManager.sceneLoaded += CaptureScene;
        SceneManager.sceneUnloaded -= ReleaseScene;
        SceneManager.sceneUnloaded += ReleaseScene;
    }

    public static void SetLocale(string locale)
    {
        if (locale != English && locale != Vietnamese) return;
        bool changed = Current != locale;
        PlayerPrefs.SetString(LocaleKey, locale);
        PlayerPrefs.Save();
        if (!changed) return;

        foreach (var entry in Sources.ToArray())
        {
            if (entry.Key != null) Render(entry.Key, entry.Value, locale);
        }
        foreach (var dropdown in DropdownSources.Keys.ToArray())
            if (dropdown != null) RefreshOptions(dropdown);
        Changed?.Invoke();
    }

    public static string OptionLocale(string label)
    {
        switch (label?.Trim().ToUpperInvariant())
        {
            case "ENGLISH": return English;
            case "VIETNAMESE":
            case "TIẾNG VIỆT": return Vietnamese;
            default: return null;
        }
    }

    public static void SetText(TMP_Text target, string source)
    {
        if (target == null) return;
        source ??= "";
        if (Sources.TryGetValue(target, out string previous))
        {
            if (previous == source) return;
        }
        else if (IsWorldText(target))
        {
            WorldTextStyles.Add(target, new WorldTextStyle(target));
        }
        Sources[target] = source;
        Render(target, source, Current);
    }

    private static bool IsWorldText(TMP_Text text)
    {
        if (text is TextMeshPro) return true;
        var canvas = text.GetComponentInParent<Canvas>(true);
        return canvas != null && canvas.rootCanvas.renderMode == RenderMode.WorldSpace;
    }

    private static void Render(TMP_Text target, string source, string locale)
    {
        string value = locale == Vietnamese ? TranslateVietnamese(source) : source;
        if (WorldTextStyles.TryGetValue(target, out WorldTextStyle style))
            style.Apply(target, value != source);
        target.text = value;
    }

    private sealed class WorldTextStyle
    {
        private readonly float size, min, max;
        private readonly TextWrappingModes wrapping;
        private readonly bool autosize;

        public WorldTextStyle(TMP_Text text)
        {
            size = text.fontSize;
            min = text.fontSizeMin;
            max = text.fontSizeMax;
            wrapping = text.textWrappingMode;
            autosize = text.enableAutoSizing;
        }

        public void Apply(TMP_Text text, bool translated)
        {
            text.fontSize = size;
            text.fontSizeMin = translated && !autosize ? size * 0.8f : min;
            text.fontSizeMax = translated && !autosize ? size : max;
            text.textWrappingMode = translated ? TextWrappingModes.Normal : wrapping;
            text.enableAutoSizing = translated || autosize;
        }
    }

    // Only register dropdowns whose option index, rather than visible label, drives settings.
    public static void RegisterOptions(TMP_Dropdown dropdown)
    {
        if (dropdown == null || DropdownSources.ContainsKey(dropdown)) return;
        DropdownSources.Add(dropdown, dropdown.options.Select(option => option.text).ToArray());
        RefreshOptions(dropdown);
    }

    private static void RefreshOptions(TMP_Dropdown dropdown)
    {
        var source = DropdownSources[dropdown];
        if (source.Length != dropdown.options.Count) return;
        for (int i = 0; i < source.Length; i++)
            dropdown.options[i].text = Translate(source[i]);
        dropdown.RefreshShownValue();
    }

    private static void CaptureScene(Scene scene, LoadSceneMode mode)
    {
        foreach (var root in scene.GetRootGameObjects())
        foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (Sources.ContainsKey(text)) continue;
            if (text.GetComponentInParent<TMP_Dropdown>(true) != null) continue;
            if (TranslateVietnamese(text.text) != text.text) SetText(text, text.text);
        }
    }

    private static void ReleaseScene(Scene scene)
    {
        foreach (var text in Sources.Keys.ToArray())
        {
            if (text != null && text.gameObject.scene != scene) continue;
            Sources.Remove(text);
            WorldTextStyles.Remove(text);
        }
        foreach (var dropdown in DropdownSources.Keys.ToArray())
            if (dropdown == null || dropdown.gameObject.scene == scene) DropdownSources.Remove(dropdown);
    }

    public static string Translate(string source) =>
        Current == Vietnamese ? TranslateVietnamese(source) : source;

    private static string TranslateVietnamese(string source)
    {
        if (string.IsNullOrEmpty(source)) return source;
        if (translations == null)
        {
            translations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var catalog = Resources.Load<TextAsset>("VietnameseText");
            if (catalog != null)
            {
                foreach (string line in catalog.text.Split('\n'))
                {
                    int separator = line.IndexOf('\t');
                    if (separator < 1) continue;
                    string key = line.Substring(0, separator).Replace(@"\n", "\n");
                    string value = line.Substring(separator + 1).TrimEnd('\r').Replace(@"\n", "\n");
                    translations[key] = value;
                }
            }
            if (translations.Count > 0)
            {
                string alternatives = string.Join("|", translations.Keys.Where(key => !key.Contains('\n')).OrderByDescending(key => key.Length).Select(Regex.Escape));
                phrasePattern = new Regex(@"(?<![\p{L}\p{N}_])(?:" + alternatives + @")(?![\p{L}\p{N}_])",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            }
        }
        string trimmed = source.Trim();
        if (translations.TryGetValue(trimmed.Replace("\r\n", "\n"), out string translated))
        {
            int first = source.IndexOf(trimmed, StringComparison.Ordinal);
            return source.Substring(0, first) + translated + source.Substring(first + trimmed.Length);
        }
        return phrasePattern?.Replace(source, match => translations[match.Value]) ?? source;
    }
}