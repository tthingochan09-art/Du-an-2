
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GraphicsSettings : MonoBehaviour
{
    [Header("Existing Graphics Settings UI")]
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private TMP_Dropdown aspectDropdown;
    [SerializeField] private TMP_Dropdown displayModeDropdown;
    [SerializeField] private TMP_Dropdown refreshDropdown;
    [SerializeField] private TMP_Dropdown qualityDropdown;
    [SerializeField] private Toggle vSyncToggle;
    [SerializeField] private Slider fov;

    private readonly List<Vector2Int> sizes = new List<Vector2Int>();
    private readonly List<RefreshRate> rates = new List<RefreshRate>();

    private const string WidthKey = "ResolutionWidth";
    private const string HeightKey = "ResolutionHeight";
    private const string AspectKey = "AspectRatioIndex";
    private const string DisplayKey = "DisplayModeIndex";
    private const string RefreshKey = "RefreshHz";
    private const string QualityKey = "GraphicsQuality";
    private const string VSyncKey = "GraphicsVSync";
    private const string FovKey = "CameraFOV";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void LoadSavedGraphicsAtStartup()
    {
        if (PlayerPrefs.HasKey(QualityKey))
        {
            int quality = Mathf.Clamp(
                PlayerPrefs.GetInt(QualityKey),
                0,
                Mathf.Max(0, QualitySettings.names.Length - 1)
            );

            QualitySettings.SetQualityLevel(quality, true);
        }

        if (PlayerPrefs.HasKey(VSyncKey))
        {
            QualitySettings.vSyncCount =
                PlayerPrefs.GetInt(VSyncKey) == 1 ? 1 : 0;
        }

        if (PlayerPrefs.HasKey(WidthKey) &&
            PlayerPrefs.HasKey(HeightKey))
        {
            int width = PlayerPrefs.GetInt(WidthKey);
            int height = PlayerPrefs.GetInt(HeightKey);
            int mode = PlayerPrefs.GetInt(DisplayKey, 1);
            int hz = PlayerPrefs.GetInt(RefreshKey, 60);

            if (width > 0 && height > 0)
            {
                RefreshRate refresh = new RefreshRate
                {
                    numerator = (uint)Mathf.Max(1, hz),
                    denominator = 1
                };

                Screen.SetResolution(
                    width,
                    height,
                    ModeFromIndex(mode),
                    refresh
                );
            }
        }
    }

    private void Start()
    {
        if (resolutionDropdown == null)
            resolutionDropdown = FindControl<TMP_Dropdown>(
                "ResolutionDropdown"
            );

        if (aspectDropdown == null)
            aspectDropdown = FindControl<TMP_Dropdown>(
                "AspectRatioDropdown"
            );

        if (displayModeDropdown == null)
            displayModeDropdown = FindControl<TMP_Dropdown>(
                "DisplayModeDropdown"
            );

        if (refreshDropdown == null)
            refreshDropdown = FindControl<TMP_Dropdown>(
                "RefreshRateDropdown"
            );

        if (qualityDropdown == null)
            qualityDropdown = FindControl<TMP_Dropdown>(
                "QualityDropdown",
                "OverallQualityDropdown"
            );

        if (vSyncToggle == null)
            vSyncToggle = FindControlInRow<Toggle>("VSyncRow");

        if (fov == null)
            fov = FindControl<Slider>("Slider_FOV");

        if (aspectDropdown == null || resolutionDropdown == null)
        {
            Debug.LogError(
                "GraphicsSettings: Missing AspectRatio or Resolution Dropdown.",
                this
            );
            return;
        }

        // ONLY TWO ASPECT RATIOS
        aspectDropdown.ClearOptions();

        aspectDropdown.AddOptions(
            new List<string> { "16:9", "16:10" }
        );

        if (displayModeDropdown != null)
        {
            displayModeDropdown.ClearOptions();

            displayModeDropdown.AddOptions(
                new List<string>
                {
                    "Fullscreen",
                    "Windowed",
                    "Borderless"
                }
            );

            int displayIndex = PlayerPrefs.GetInt(
                DisplayKey,
                ModeToIndex(Screen.fullScreenMode)
            );

            displayModeDropdown.SetValueWithoutNotify(
                Mathf.Clamp(displayIndex, 0, 2)
            );

            displayModeDropdown.RefreshShownValue();
        }

        if (qualityDropdown != null)
        {
            qualityDropdown.ClearOptions();

            qualityDropdown.AddOptions(
                new List<string>(QualitySettings.names)
            );

            qualityDropdown.SetValueWithoutNotify(
                Mathf.Clamp(
                    PlayerPrefs.GetInt(
                        QualityKey,
                        QualitySettings.GetQualityLevel()
                    ),
                    0,
                    Mathf.Max(0, qualityDropdown.options.Count - 1)
                )
            );

            qualityDropdown.RefreshShownValue();

            // Existing project localization support
            GameLanguage.RegisterOptions(qualityDropdown);
        }

        if (vSyncToggle != null)
        {
            bool enabled = PlayerPrefs.GetInt(
                VSyncKey,
                QualitySettings.vSyncCount > 0 ? 1 : 0
            ) == 1;

            vSyncToggle.SetIsOnWithoutNotify(enabled);
        }

        if (fov != null)
        {
            fov.minValue = 50f;
            fov.maxValue = 100f;
            fov.wholeNumbers = true;

            fov.SetValueWithoutNotify(
                PlayerPrefs.GetFloat(FovKey, 60f)
            );
        }

        Vector2Int savedSize = new Vector2Int(
            PlayerPrefs.GetInt(WidthKey, Screen.width),
            PlayerPrefs.GetInt(HeightKey, Screen.height)
        );

        int initialAspect = PlayerPrefs.GetInt(
            AspectKey,
            RatioIndex(savedSize)
        );

        aspectDropdown.SetValueWithoutNotify(
            Mathf.Clamp(initialAspect, 0, 1)
        );

        aspectDropdown.RefreshShownValue();

        PopulateResolutions(savedSize);

        aspectDropdown.onValueChanged.AddListener(OnAspectChanged);
        resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);

        if (displayModeDropdown != null)
            displayModeDropdown.onValueChanged.AddListener(OnDisplayChanged);

        if (refreshDropdown != null)
            refreshDropdown.onValueChanged.AddListener(OnRefreshChanged);

        if (qualityDropdown != null)
            qualityDropdown.onValueChanged.AddListener(OnQualityChanged);

        if (vSyncToggle != null)
            vSyncToggle.onValueChanged.AddListener(OnVSyncChanged);

        if (fov != null)
            fov.onValueChanged.AddListener(OnFovChanged);
    }

    private void OnDestroy()
    {
        if (aspectDropdown != null)
            aspectDropdown.onValueChanged.RemoveListener(OnAspectChanged);

        if (resolutionDropdown != null)
            resolutionDropdown.onValueChanged.RemoveListener(OnResolutionChanged);

        if (displayModeDropdown != null)
            displayModeDropdown.onValueChanged.RemoveListener(OnDisplayChanged);

        if (refreshDropdown != null)
            refreshDropdown.onValueChanged.RemoveListener(OnRefreshChanged);

        if (qualityDropdown != null)
            qualityDropdown.onValueChanged.RemoveListener(OnQualityChanged);

        if (vSyncToggle != null)
            vSyncToggle.onValueChanged.RemoveListener(OnVSyncChanged);

        if (fov != null)
            fov.onValueChanged.RemoveListener(OnFovChanged);
    }

    private void OnAspectChanged(int index)
    {
        PopulateResolutions(null);
        ApplyResolution();
    }

    private void OnDisplayChanged(int index)
    {
        PopulateResolutions(null);
        ApplyResolution();
    }

    private void OnResolutionChanged(int index)
    {
        PopulateRefreshRates();
        ApplyResolution();
    }

    private void OnRefreshChanged(int index)
    {
        ApplyResolution();
    }

    private void OnQualityChanged(int index)
    {
        QualitySettings.SetQualityLevel(index, true);

        if (vSyncToggle != null)
        {
            QualitySettings.vSyncCount =
                vSyncToggle.isOn ? 1 : 0;
        }

        PlayerPrefs.SetInt(QualityKey, index);
        PlayerPrefs.Save();
    }

    private void OnVSyncChanged(bool enabled)
    {
        QualitySettings.vSyncCount = enabled ? 1 : 0;

        PlayerPrefs.SetInt(VSyncKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void OnFovChanged(float value)
    {
        PlayerPrefs.SetFloat(FovKey, value);
        PlayerPrefs.Save();

        if (Camera.main != null)
            Camera.main.fieldOfView = value;
    }

    private void PopulateResolutions(Vector2Int? preferred)
    {
        Vector2Int previous = preferred ?? SelectedSize();

        sizes.Clear();

        bool sixteenTen = aspectDropdown.value == 1;
        FullScreenMode mode = SelectedMode();

        foreach (Resolution r in Screen.resolutions)
        {
            Vector2Int size = new Vector2Int(
                r.width,
                r.height
            );

            if (MatchesRatio(size, sixteenTen))
                AddSize(size);
        }

        if (mode != FullScreenMode.ExclusiveFullScreen)
            AddWindowSizes(sixteenTen);

        if (sizes.Count == 0 &&
            mode == FullScreenMode.ExclusiveFullScreen)
        {
            Debug.LogWarning(
                "No fullscreen resolution for selected aspect ratio. " +
                "Switching to Windowed."
            );

            if (displayModeDropdown != null)
            {
                displayModeDropdown.SetValueWithoutNotify(1);
                displayModeDropdown.RefreshShownValue();
            }

            AddWindowSizes(sixteenTen);
        }

        if (sizes.Count == 0)
        {
            sizes.Add(
                sixteenTen
                ? new Vector2Int(960, 600)
                : new Vector2Int(960, 540)
            );
        }

        sizes.Sort(
            (a, b) => (a.x * a.y).CompareTo(b.x * b.y)
        );

        List<string> labels = new List<string>();

        foreach (Vector2Int size in sizes)
        {
            labels.Add(size.x + " x " + size.y);
        }

        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(labels);

        int selected = sizes.FindIndex(x => x == previous);

        if (selected < 0)
        {
            selected = 0;
            long best = long.MaxValue;

            for (int i = 0; i < sizes.Count; i++)
            {
                long distance =
                    Math.Abs((long)sizes[i].x - previous.x) +
                    Math.Abs((long)sizes[i].y - previous.y);

                if (distance < best)
                {
                    best = distance;
                    selected = i;
                }
            }
        }

        resolutionDropdown.SetValueWithoutNotify(selected);
        resolutionDropdown.RefreshShownValue();

        PopulateRefreshRates();
    }

    private void PopulateRefreshRates()
    {
        if (refreshDropdown == null || sizes.Count == 0)
            return;

        rates.Clear();

        Vector2Int size = SelectedSize();

        if (SelectedMode() == FullScreenMode.ExclusiveFullScreen)
        {
            foreach (Resolution r in Screen.resolutions)
            {
                if (r.width != size.x || r.height != size.y)
                    continue;

                int hz = Mathf.RoundToInt(
                    (float)r.refreshRateRatio.value
                );

                bool exists = rates.Exists(
                    x => Mathf.RoundToInt((float)x.value) == hz
                );

                if (!exists)
                    rates.Add(r.refreshRateRatio);
            }
        }

        if (rates.Count == 0)
            rates.Add(Screen.currentResolution.refreshRateRatio);

        List<string> labels = new List<string>();

        foreach (RefreshRate rate in rates)
        {
            int hz = Mathf.RoundToInt((float)rate.value);
            labels.Add(hz + " Hz");
        }

        refreshDropdown.ClearOptions();
        refreshDropdown.AddOptions(labels);

        int savedHz = PlayerPrefs.GetInt(
            RefreshKey,
            Mathf.RoundToInt((float)rates[0].value)
        );

        int chosen = rates.FindIndex(
            x => Mathf.RoundToInt((float)x.value) == savedHz
        );

        refreshDropdown.SetValueWithoutNotify(
            chosen < 0 ? 0 : chosen
        );

        refreshDropdown.RefreshShownValue();

        refreshDropdown.interactable =
            SelectedMode() == FullScreenMode.ExclusiveFullScreen;
    }

    public void ApplyResolution()
    {
        if (sizes.Count == 0)
            return;

        Vector2Int size = SelectedSize();
        FullScreenMode mode = SelectedMode();

        RefreshRate rate =
            rates.Count > 0 && refreshDropdown != null
            ? rates[Mathf.Clamp(
                refreshDropdown.value,
                0,
                rates.Count - 1
            )]
            : Screen.currentResolution.refreshRateRatio;

        Screen.SetResolution(
            size.x,
            size.y,
            mode,
            rate
        );

        PlayerPrefs.SetInt(WidthKey, size.x);
        PlayerPrefs.SetInt(HeightKey, size.y);
        PlayerPrefs.SetInt(AspectKey, aspectDropdown.value);
        PlayerPrefs.SetInt(DisplayKey, ModeToIndex(mode));
        PlayerPrefs.SetInt(
            RefreshKey,
            Mathf.RoundToInt((float)rate.value)
        );

        PlayerPrefs.Save();

        Debug.Log(
            "Applied graphics: " +
            size.x + "x" + size.y +
            " | " +
            (aspectDropdown.value == 0 ? "16:9" : "16:10") +
            " | " + mode
        );
    }

    private Vector2Int SelectedSize()
    {
        if (sizes.Count > 0 && resolutionDropdown != null)
        {
            int index = Mathf.Clamp(
                resolutionDropdown.value,
                0,
                sizes.Count - 1
            );

            return sizes[index];
        }

        return new Vector2Int(Screen.width, Screen.height);
    }

    private FullScreenMode SelectedMode()
    {
        int index = displayModeDropdown != null
            ? displayModeDropdown.value
            : 1;

        return ModeFromIndex(index);
    }

    private static FullScreenMode ModeFromIndex(int index)
    {
        if (index == 0)
            return FullScreenMode.ExclusiveFullScreen;

        if (index == 2)
            return FullScreenMode.FullScreenWindow;

        return FullScreenMode.Windowed;
    }

    private static int ModeToIndex(FullScreenMode mode)
    {
        if (mode == FullScreenMode.ExclusiveFullScreen)
            return 0;

        if (mode == FullScreenMode.FullScreenWindow)
            return 2;

        return 1;
    }

    private static int RatioIndex(Vector2Int size)
    {
        if (size.y <= 0)
            return 0;

        float ratio = (float)size.x / size.y;

        return Mathf.Abs(ratio - 1.6f) < 0.01f ? 1 : 0;
    }

    private static bool MatchesRatio(
        Vector2Int size,
        bool sixteenTen
    )
    {
        if (size.y <= 0)
            return false;

        float desired = sixteenTen
            ? 1.6f
            : 16f / 9f;

        float actual = (float)size.x / size.y;

        return Mathf.Abs(actual - desired) < 0.005f;
    }

    private void AddSize(Vector2Int size)
    {
        if (!sizes.Contains(size))
            sizes.Add(size);
    }

    private void AddWindowSizes(bool sixteenTen)
    {
        Vector2Int[] presets;

        if (sixteenTen)
        {
            presets = new[]
            {
                new Vector2Int(960, 600),
                new Vector2Int(1024, 640),
                new Vector2Int(1280, 800),
                new Vector2Int(1440, 900),
                new Vector2Int(1680, 1050),
                new Vector2Int(1920, 1200)
            };
        }
        else
        {
            presets = new[]
            {
                new Vector2Int(960, 540),
                new Vector2Int(1024, 576),
                new Vector2Int(1280, 720),
                new Vector2Int(1600, 900),
                new Vector2Int(1920, 1080)
            };
        }

        foreach (Vector2Int size in presets)
        {
            if (size.x <= Screen.currentResolution.width &&
                size.y <= Screen.currentResolution.height - 80)
            {
                AddSize(size);
            }
        }
    }

    private Transform SearchRoot()
    {
        if (resolutionDropdown != null &&
            resolutionDropdown.transform.parent != null &&
            resolutionDropdown.transform.parent.parent != null)
        {
            return resolutionDropdown.transform.parent.parent;
        }

        return transform;
    }

    private T FindControl<T>(
        params string[] names
    ) where T : Component
    {
        Transform root = SearchRoot();

        foreach (Transform child in
                 root.GetComponentsInChildren<Transform>(true))
        {
            foreach (string name in names)
            {
                if (child.name == name &&
                    child.TryGetComponent<T>(out var component))
                {
                    return component;
                }
            }
        }

        return null;
    }

    private T FindControlInRow<T>(
        string rowName
    ) where T : Component
    {
        Transform root = SearchRoot();

        foreach (Transform child in
                 root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == rowName)
            {
                return child.GetComponentInChildren<T>(true);
            }
        }

        return null;
    }
}
