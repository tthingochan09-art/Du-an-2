
using UnityEngine;
using UnityEngine.UI;

public class GameplaySettings : MonoBehaviour
{
    [Header("Subtitle")]
    public Toggle subtitlesToggle;

    [Header("Invert Camera")]
    public Toggle invertCameraToggle;

    [Header("Show Tutorials")]
    public Toggle showTutorialsToggle;

    [Header("Show Hints")]
    public Toggle showHintsToggle;

    // PlayerPrefs Keys
    private const string SubtitlesKey = "GameSubtitles";
    private const string InvertKey = "InvertCameraY";
    private const string TutorialsKey = "ShowTutorials";
    private const string HintsKey = "ShowHints";

    void Start()
    {
        // Kiem tra cac Toggle
        if (subtitlesToggle == null ||
            invertCameraToggle == null ||
            showTutorialsToggle == null ||
            showHintsToggle == null)
        {
            Debug.LogError(
                "GameplaySettings: Chua gan du 4 Toggle!"
            );
            return;
        }

        // Tai du lieu da luu
        bool subtitles = PlayerPrefs.GetInt(
            SubtitlesKey, 1
        ) == 1;

        bool invertCamera = PlayerPrefs.GetInt(
            InvertKey, 0
        ) == 1;

        bool tutorials = PlayerPrefs.GetInt(
            TutorialsKey, 1
        ) == 1;

        bool hints = PlayerPrefs.GetInt(
            HintsKey, 1
        ) == 1;

        // Gan gia tri ma khong goi su kien
        subtitlesToggle.SetIsOnWithoutNotify(subtitles);
        invertCameraToggle.SetIsOnWithoutNotify(invertCamera);
        showTutorialsToggle.SetIsOnWithoutNotify(tutorials);
        showHintsToggle.SetIsOnWithoutNotify(hints);

        // Dang ky su kien
        subtitlesToggle.onValueChanged.AddListener(
            SetSubtitles
        );

        invertCameraToggle.onValueChanged.AddListener(
            SetInvertCamera
        );

        showTutorialsToggle.onValueChanged.AddListener(
            SetShowTutorials
        );

        showHintsToggle.onValueChanged.AddListener(
            SetShowHints
        );
    }

    // ==============================
    // SUBTITLES
    // ==============================
    public void SetSubtitles(bool enabled)
    {
        PlayerPrefs.SetInt(
            SubtitlesKey, enabled ? 1 : 0
        );

        PlayerPrefs.Save();
    }

    // ==============================
    // INVERT CAMERA
    // ==============================
    public void SetInvertCamera(bool enabled)
    {
        PlayerPrefs.SetInt(
            InvertKey, enabled ? 1 : 0
        );

        PlayerPrefs.Save();
    }

    // ==============================
    // SHOW TUTORIALS
    // ==============================
    public void SetShowTutorials(bool enabled)
    {
        PlayerPrefs.SetInt(
            TutorialsKey, enabled ? 1 : 0
        );

        PlayerPrefs.Save();
    }

    // ==============================
    // SHOW HINTS
    // ==============================
    public void SetShowHints(bool enabled)
    {
        PlayerPrefs.SetInt(
            HintsKey, enabled ? 1 : 0
        );

        PlayerPrefs.Save();
    }

    // ==============================
    // RESET GAMEPLAY SETTINGS
    // ==============================
    public void ResetGameplaySettings()
    {
        if (subtitlesToggle == null ||
            invertCameraToggle == null ||
            showTutorialsToggle == null ||
            showHintsToggle == null)
            return;

        subtitlesToggle.SetIsOnWithoutNotify(true);
        invertCameraToggle.SetIsOnWithoutNotify(false);
        showTutorialsToggle.SetIsOnWithoutNotify(true);
        showHintsToggle.SetIsOnWithoutNotify(true);

        SetSubtitles(true);
        SetInvertCamera(false);
        SetShowTutorials(true);
        SetShowHints(true);
    }

    // ==============================
    // CLEAN UP
    // ==============================
    void OnDestroy()
    {
        if (subtitlesToggle != null)
        {
            subtitlesToggle.onValueChanged.RemoveListener(
                SetSubtitles
            );
        }

        if (invertCameraToggle != null)
        {
            invertCameraToggle.onValueChanged.RemoveListener(
                SetInvertCamera
            );
        }

        if (showTutorialsToggle != null)
        {
            showTutorialsToggle.onValueChanged.RemoveListener(
                SetShowTutorials
            );
        }

        if (showHintsToggle != null)
        {
            showHintsToggle.onValueChanged.RemoveListener(
                SetShowHints
            );
        }
    }
}
