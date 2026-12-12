
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ControlsSettings : MonoBehaviour
{
    [Header("Mouse Sensitivity UI")]
    public Slider sensitivitySlider;
    public TMP_Text sensitivityValue;

    [Header("Default Settings")]
    [Range(0.1f, 5f)]
    public float defaultSensitivity = 1f;

    public const string SensitivityKey = "MouseSensitivity";

    void Start()
    {
        if (sensitivitySlider == null)
        {
            Debug.LogError(
                "ControlsSettings: Chua gan SensitivitySlider!"
            );
            return;
        }

        // Thiet lap gia tri Slider
        sensitivitySlider.minValue = 0.1f;
        sensitivitySlider.maxValue = 5f;
        sensitivitySlider.wholeNumbers = false;

        // Doc du lieu da luu
        float savedValue = PlayerPrefs.GetFloat(
            SensitivityKey,
            defaultSensitivity
        );

        savedValue = Mathf.Clamp(savedValue, 0.1f, 5f);

        // Gan gia tri ma khong kich hoat su kien
        sensitivitySlider.SetValueWithoutNotify(savedValue);

        UpdateSensitivityText(savedValue);

        // Lang nghe khi nguoi cho keo Slider
        sensitivitySlider.onValueChanged.AddListener(
            SetMouseSensitivity
        );
    }

    public void SetMouseSensitivity(float value)
    {
        value = Mathf.Clamp(value, 0.1f, 5f);

        UpdateSensitivityText(value);

        // Luu gia tri
        PlayerPrefs.SetFloat(SensitivityKey, value);
        PlayerPrefs.Save();
    }

    void UpdateSensitivityText(float value)
    {
        if (sensitivityValue != null)
        {
            sensitivityValue.text = value.ToString("F1");
        }
    }

    public void ResetSensitivity()
    {
        sensitivitySlider.value = defaultSensitivity;
    }

    void OnDestroy()
    {
        if (sensitivitySlider != null)
        {
            sensitivitySlider.onValueChanged.RemoveListener(
                SetMouseSensitivity
            );
        }
    }
}
