using UnityEngine;
using TMPro;
using System.Text.RegularExpressions;

public class AspectRatioRuntime : MonoBehaviour
{
    [Header("Existing Graphics Settings")]
    [SerializeField] private TMP_Dropdown aspectRatioDropdown;
    [SerializeField] private TMP_Dropdown resolutionDropdown;

    // Gọi khi người chơi đổi tỉ lệ
    public void OnRatioChanged(int index)
    {
        ApplyNow();
    }

    // Có thể gọi từ nút Apply
    public void ApplyNow()
    {
        if (aspectRatioDropdown == null)
        {
            Debug.LogWarning("Aspect Ratio Dropdown is missing!");
            return;
        }

        string ratio = aspectRatioDropdown.options[
            aspectRatioDropdown.value
        ].text.Trim().Replace(" ", "");

        int width = 1280;

        // Lấy chiều rộng từ Resolution Dropdown đang có
        if (resolutionDropdown != null)
        {
            string selected = resolutionDropdown.options[
                resolutionDropdown.value
            ].text;

            Match match = Regex.Match(
                selected, @"(\d+)\s*[x×]\s*(\d+)"
            );

            if (match.Success)
            {
                width = int.Parse(match.Groups[1].Value);
            }
        }

        int height;

        switch (ratio)
        {
            case "16:9":
                height = Mathf.RoundToInt(width * 9f / 16f);
                break;

            case "16:10":
                height = Mathf.RoundToInt(width * 10f / 16f);
                break;

            default:
                Debug.LogWarning("Unsupported ratio: " + ratio);
                return;
        }

        // Thử trong Windowed Mode để thấy rõ tỉ lệ
        Screen.SetResolution(
            width,
            height,
            FullScreenMode.Windowed
        );

        // Cập nhật nhãn Resolution Dropdown cho khớp
        if (resolutionDropdown != null)
        {
            string newLabel = width + " x " + height;
            int found = -1;

            for (int i = 0; i < resolutionDropdown.options.Count; i++)
            {
                string label = resolutionDropdown.options[i].text;
                Match m = Regex.Match(
                    label, @"(\d+)\s*[x×]\s*(\d+)"
                );

                if (m.Success &&
                    int.Parse(m.Groups[1].Value) == width &&
                    int.Parse(m.Groups[2].Value) == height)
                {
                    found = i;
                    break;
                }
            }

            if (found < 0)
            {
                resolutionDropdown.options.Add(
                    new TMP_Dropdown.OptionData(newLabel)
                );
                found = resolutionDropdown.options.Count - 1;
            }

            resolutionDropdown.SetValueWithoutNotify(found);
            resolutionDropdown.RefreshShownValue();
        }

        Debug.Log(
            "Aspect Ratio Applied: " + width + " x " + height
        );
    }
}
