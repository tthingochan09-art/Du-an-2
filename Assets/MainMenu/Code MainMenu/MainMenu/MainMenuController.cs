
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class MainMenuController : MonoBehaviour
{
    [Header("Main Menu")]
    public GameObject mainMenuPanel;

    [Header("Settings")]
    public SlidePanel settingsPanel;

    [Header("Campaign")]
    public SlidePanel campaignPanel;

    [SerializeField] private ChapterSceneLoader chapterSceneLoader;

    private bool isTransitioning = false;

    void Start()
    {
        // Ẩn hai bảng khi bắt đầu game
        settingsPanel.HideImmediate();
        campaignPanel.HideImmediate();

        // Hiện Menu chính
        mainMenuPanel.SetActive(true);
    }

    // MỞ SETTING
    public void OpenSettings()
    {
        if (isTransitioning) return;

        StartCoroutine(OpenSettingsRoutine());
    }

    IEnumerator OpenSettingsRoutine()
    {
        isTransitioning = true;

        mainMenuPanel.SetActive(false);
        campaignPanel.HideImmediate();

        settingsPanel.Show();

        yield return new WaitForSecondsRealtime(
            settingsPanel.duration
        );

        isTransitioning = false;
    }

    // ĐÓNG SETTING
    public void CloseSettings()
    {
        if (isTransitioning) return;

        StartCoroutine(CloseSettingsRoutine());
    }

    IEnumerator CloseSettingsRoutine()
    {
        isTransitioning = true;

        settingsPanel.Hide();

        yield return new WaitForSecondsRealtime(
            settingsPanel.duration
        );

        mainMenuPanel.SetActive(true);

        isTransitioning = false;
    }

    // MỞ CAMPAIGN
    public void OpenCampaign()
    {
        if (isTransitioning) return;

        StartCoroutine(OpenCampaignRoutine());
    }

    IEnumerator OpenCampaignRoutine()
    {
        isTransitioning = true;

        mainMenuPanel.SetActive(false);
        settingsPanel.HideImmediate();

        campaignPanel.Show();

        yield return new WaitForSecondsRealtime(
            campaignPanel.duration
        );

        isTransitioning = false;
    }

    // ĐÓNG CAMPAIGN
    public void CloseCampaign()
    {
        if (isTransitioning) return;

        StartCoroutine(CloseCampaignRoutine());
    }

    IEnumerator CloseCampaignRoutine()
    {
        isTransitioning = true;

        campaignPanel.Hide();

        yield return new WaitForSecondsRealtime(
            campaignPanel.duration
        );

        mainMenuPanel.SetActive(true);

        isTransitioning = false;
    }

    // TIẾP TỤC GAME
    public void ContinueGame()
    {
        if (isTransitioning)
            return;
        if (chapterSceneLoader == null)
        {
            Debug.LogError("Continue requires a ChapterSceneLoader reference.", this);
            return;
        }
        chapterSceneLoader.ContinueChapterOne();
    }

    // THOÁT GAME
    public void ExitGame()
    {
        Debug.Log("Exit Game");

        Application.Quit();
    }
}
