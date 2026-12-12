
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InterfaceSettings : MonoBehaviour
{
    [Header("Language")]
    public TMP_Dropdown languageDropdown;

    [Header("Crosshair")]
    public Toggle crosshairToggle;

    [Header("HUD Opacity")]
    public Slider hudOpacitySlider;
    public TMP_Text hudOpacityValue;

    [Header("Objective")]
    public Toggle objectiveToggle;

    // Ten cac bien luu
    public const string LanguageKey = "GameLanguage";
    public const string CrosshairKey = "ShowCrosshair";
    public const string HUDOpacityKey = "HUDOpacity";
    public const string ObjectiveKey = "ShowObjective";

    void Start()
    {
        if (crosshairToggle == null ||
            hudOpacitySlider == null ||
            objectiveToggle == null)
        {
            Debug.LogError(
                "InterfaceSettings: Chua gan du Object!"
            );
            return;
        }

        // Doc gia tri da luu
        bool crosshair = PlayerPrefs.GetInt(
            CrosshairKey, 1
        ) == 1;

        float hudOpacity = PlayerPrefs.GetFloat(
            HUDOpacityKey, 1f
        );

        bool objective = PlayerPrefs.GetInt(
            ObjectiveKey, 1
        ) == 1;

        // Gioi han gia tri hop le
        hudOpacity = Mathf.Clamp01(hudOpacity);

        hudOpacitySlider.minValue = 0f;
        hudOpacitySlider.maxValue = 1f;
        hudOpacitySlider.wholeNumbers = false;

        // Hien thi gia tri da luu
        crosshairToggle.SetIsOnWithoutNotify(crosshair);
        hudOpacitySlider.SetValueWithoutNotify(hudOpacity);
        objectiveToggle.SetIsOnWithoutNotify(objective);

        UpdateOpacityText(hudOpacity);

        // Ket noi su kien
        crosshairToggle.onValueChanged.AddListener(
            SetCrosshair
        );

        hudOpacitySlider.onValueChanged.AddListener(
            SetHUDOpacity
        );

        objectiveToggle.onValueChanged.AddListener(
            SetObjective
        );
    }

    void OnEnable()
    {
        if (languageDropdown == null) return;
        bool hasPersistentListener = false;
        for (int i = 0; i < languageDropdown.onValueChanged.GetPersistentEventCount(); i++)
        {
            if (languageDropdown.onValueChanged.GetPersistentTarget(i) == this &&
                languageDropdown.onValueChanged.GetPersistentMethodName(i) == nameof(SetLanguage) &&
                languageDropdown.onValueChanged.GetPersistentListenerState(i) != UnityEngine.Events.UnityEventCallState.Off)
                hasPersistentListener = true;
        }
        if (!hasPersistentListener) languageDropdown.onValueChanged.AddListener(SetLanguage);
        GameLanguage.Changed += SyncLanguageDropdown;
        SyncLanguageDropdown();
    }

    void OnDisable()
    {
        GameLanguage.Changed -= SyncLanguageDropdown;
        if (languageDropdown != null) languageDropdown.onValueChanged.RemoveListener(SetLanguage);
    }

    private void SyncLanguageDropdown()
    {
        for (int i = 0; i < languageDropdown.options.Count; i++)
        {
            var option = languageDropdown.options[i];
            string locale = GameLanguage.OptionLocale(option.text);
            if (locale == GameLanguage.Vietnamese) option.text = "Tiếng Việt";
            if (locale == GameLanguage.Current) languageDropdown.SetValueWithoutNotify(i);
        }
        languageDropdown.RefreshShownValue();
    }

    public void SetLanguage(int index)
    {
        if (languageDropdown == null || index < 0 || index >= languageDropdown.options.Count) return;
        GameLanguage.SetLocale(GameLanguage.OptionLocale(languageDropdown.options[index].text));
    }

    public void SetCrosshair(bool enabled)
    {
        PlayerPrefs.SetInt(
            CrosshairKey, enabled ? 1 : 0
        );

        PlayerPrefs.Save();
    }

    public void SetHUDOpacity(float value)
    {
        value = Mathf.Clamp01(value);

        UpdateOpacityText(value);

        PlayerPrefs.SetFloat(HUDOpacityKey, value);
        PlayerPrefs.Save();
    }

    public void SetObjective(bool enabled)
    {
        PlayerPrefs.SetInt(
            ObjectiveKey, enabled ? 1 : 0
        );

        PlayerPrefs.Save();
    }

    void UpdateOpacityText(float value)
    {
        if (hudOpacityValue != null)
        {
            hudOpacityValue.text =
                Mathf.RoundToInt(value * 100f) + "%";
        }
    }

    // Dat lai cai dat mac dinh
    public void ResetInterfaceSettings()
    {

        crosshairToggle.isOn = true;
        hudOpacitySlider.value = 1f;
        objectiveToggle.isOn = true;

        GameLanguage.SetLocale(GameLanguage.English);
        SetCrosshair(true);
        SetHUDOpacity(1f);
        SetObjective(true);
    }

    void OnDestroy()
    {
        if (crosshairToggle != null)
            crosshairToggle.onValueChanged.RemoveListener(
                SetCrosshair
            );

        if (hudOpacitySlider != null)
            hudOpacitySlider.onValueChanged.RemoveListener(
                SetHUDOpacity
            );

        if (objectiveToggle != null)
            objectiveToggle.onValueChanged.RemoveListener(
                SetObjective
            );
    }
}
