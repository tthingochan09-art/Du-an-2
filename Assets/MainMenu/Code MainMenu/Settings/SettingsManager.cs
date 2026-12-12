using UnityEngine;

public class SettingsManager : MonoBehaviour
{
    [Header("1. Các Panel Nội Dung (Slide Panels)")]
    public SlidePanel[] contentPanels;

    [Header("2. Viền/Hiệu ứng của Nút (CHỈ kéo hình viền con, TUYỆT ĐỐI KHÔNG kéo nút chính)")]
    public GameObject[] buttonBorders;

    [Header("Tab Mặc Định Khi Mở")]
    public int defaultTab = 0;

    void Start()
    {
        // Kích hoạt tab mặc định khi vào game
        SwitchTab(defaultTab);
    }

    // Hàm gọi khi bấm các nút chuyển tab
    public void SwitchTab(int index)
    {
        if (index < 0 || index >= contentPanels.Length || index >= buttonBorders.Length)
            return;

        // Xử lý ẩn/hiện Panel nội dung (Dùng SlidePanel mượt mà)
        for (int i = 0; i < contentPanels.Length; i++)
        {
            if (contentPanels[i] != null)
            {
                if (i == index)
                {
                    contentPanels[i].Show(); // Trượt panel được chọn ra
                }
                else
                {
                    contentPanels[i].HideImmediate(); // Ẩn ngay lập tức các panel khác
                }
            }
        }

        // Xử lý bật/tắt viền sáng của nút bấm bên trái
        for (int i = 0; i < buttonBorders.Length; i++)
        {
            if (buttonBorders[i] != null)
            {
                buttonBorders[i].SetActive(i == index); // Chỉ bật viền của nút được chọn
            }
        }
    }
}