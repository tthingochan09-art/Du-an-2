
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using TMPro;

public class AudioSettings : MonoBehaviour
{
    [Header("Audio Mixer")]
    public AudioMixer audioMixer;

    [Header("Sliders")]
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;
    public Slider ambientSlider;

    [Header("Value Texts")]
    public TMP_Text masterValue;
    public TMP_Text musicValue;
    public TMP_Text sfxValue;
    public TMP_Text ambientValue;

    [Header("Smooth Volume")]
    [Range(0.5f, 10f)]
    public float smoothSpeed = 3f;

    private static readonly string[] parameters = SettingsRuntime.VolumeParameters;
    private static readonly string[] saveKeys = SettingsRuntime.VolumeKeys;

    private float[] currentVolumes = new float[4];
    private float[] targetVolumes = new float[4];

    void Start()
    {
        if (audioMixer == null ||
            masterSlider == null ||
            musicSlider == null ||
            sfxSlider == null ||
            ambientSlider == null)
        {
            Debug.LogError("AudioSettings: Thieu reference!");
            enabled = false;
            return;
        }

        Slider[] sliders =
        {
            masterSlider,
            musicSlider,
            sfxSlider,
            ambientSlider
        };

        var defaults = SettingsRuntime.VolumeDefaults;

        for (int i = 0; i < sliders.Length; i++)
        {
            int index = i;

            sliders[i].minValue = 0f;
            sliders[i].maxValue = 1f;
            sliders[i].wholeNumbers = false;

            float saved = Mathf.Clamp01(
                PlayerPrefs.GetFloat(saveKeys[i], defaults[i])
            );

            currentVolumes[i] = saved;
            targetVolumes[i] = saved;

            sliders[i].SetValueWithoutNotify(saved);
            ApplyVolume(parameters[i], saved);
            UpdateText(i, saved);

            sliders[i].onValueChanged.AddListener(
                value => SetTargetVolume(index, value)
            );
        }
    }

    void Update()
    {
        for (int i = 0; i < 4; i++)
        {
            // Tang/giam am thanh muot theo thoi gian
            currentVolumes[i] = Mathf.MoveTowards(
                currentVolumes[i],
                targetVolumes[i],
                smoothSpeed * Time.unscaledDeltaTime
            );

            ApplyVolume(parameters[i], currentVolumes[i]);
        }
    }

    void SetTargetVolume(int index, float value)
    {
        value = Mathf.Clamp01(value);

        targetVolumes[index] = value;

        UpdateText(index, value);

        PlayerPrefs.SetFloat(saveKeys[index], value);
        PlayerPrefs.Save();
    }

    void ApplyVolume(string parameter, float value)
    {
        audioMixer.SetFloat(parameter, SettingsRuntime.ToDecibels(value));
    }

    void UpdateText(int index, float value)
    {
        TMP_Text[] texts =
        {
            masterValue,
            musicValue,
            sfxValue,
            ambientValue
        };

        if (texts[index] != null)
        {
            texts[index].text =
                Mathf.RoundToInt(value * 100f) + "%";
        }
    }

    void OnApplicationPause(bool paused)
    {
        if (paused)
            PlayerPrefs.Save();
    }

    void OnApplicationQuit()
    {
        PlayerPrefs.Save();
    }

    void OnDisable()
    {
        PlayerPrefs.Save();
    }
}
