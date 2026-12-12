
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

public class GameplayUIManager : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject pausePanel;
    public GameObject pauseSettingsPanel;
    public GameObject deathPanel;
    public GameObject missionCompletePanel;
    public GameObject objectivePanel;

    [Header("Objective Text")]
    public TMP_Text objectiveText;
    public TMP_Text objectiveProgress;

    [Header("Input Actions - Optional")]
    public InputActionAsset gameControls;
    [SerializeField] private MapController mapController;
    [SerializeField] private ForestPasswordPuzzleController forestPuzzle;

    [Header("Scene Settings")]
    public string mainMenuSceneName = "MainMenu";

    private CanvasGroup hud, quest;
    private GameObject crosshair;

    private bool isPaused;
    private bool isDead;
    private bool isComplete;

    void Start()
    {
        Time.timeScale = 1f;

        HideAllMenus();
        PopupPresentation.Widen(pausePanel?.transform.Find("PauseContent"));
        PopupPresentation.PreparePauseSettings(pauseSettingsPanel);
        WidenResultContent(deathPanel);
        WidenResultContent(missionCompletePanel);

        if (objectivePanel != null)
            objectivePanel.SetActive(true);

        SetObjective(
            "FIND THE TOMB ENTRANCE",
            1,
            3
        );

        foreach (var root in gameObject.scene.GetRootGameObjects())
        foreach (var item in root.GetComponentsInChildren<Transform>(true))
        {
            if (item.name == "HUDPanel") hud = GetDisplayGroup(item.gameObject);
            else if (item.name == "QuestUI") quest = GetDisplayGroup(item.gameObject);
            else if (item.name == "Crosshair") crosshair = item.gameObject;
        }
    }

    private static CanvasGroup GetDisplayGroup(GameObject item) =>
        item.TryGetComponent(out CanvasGroup group) ? group : item.AddComponent<CanvasGroup>();

    private static void WidenResultContent(GameObject panel)
    {
        if (panel == null) return;
        foreach (Transform child in panel.transform)
            PopupPresentation.Widen(child);
    }

    void Update()
    {
        float opacity = SettingsRuntime.HudOpacity;
        if (hud != null && hud.alpha != opacity) hud.alpha = opacity;
        float questAlpha = SettingsRuntime.Objectives ? (quest != null && hud != null && quest.transform.IsChildOf(hud.transform) ? 1f : opacity) : 0f;
        if (quest != null && quest.alpha != questAlpha) quest.alpha = questAlpha;
        if (crosshair != null && crosshair.activeSelf != SettingsRuntime.Crosshair)
            crosshair.SetActive(SettingsRuntime.Crosshair);

        if (SettingsRuntime.Pause &&
            (forestPuzzle == null || !forestPuzzle.IsOpen) &&
            (mapController == null || !mapController.IsMapOpen))
            TogglePause();
    }

    void HideAllMenus()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (pauseSettingsPanel != null)
            pauseSettingsPanel.SetActive(false);

        if (deathPanel != null)
            deathPanel.SetActive(false);

        if (missionCompletePanel != null)
            missionCompletePanel.SetActive(false);
    }

    // ==========================
    // PAUSE MENU
    // ==========================

    public void TogglePause()
    {
        if (isDead || isComplete)
            return;

        if (isPaused)
            ResumeGame();
        else
            PauseGame();
    }

    public void PauseGame()
    {
        if (isDead || isComplete)
            return;

        isPaused = true;

        Time.timeScale = 0f;

        HideAllMenus();

        if (pausePanel != null)
            pausePanel.SetActive(true);

        if (objectivePanel != null)
            objectivePanel.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        isPaused = false;

        Time.timeScale = 1f;

        if (objectivePanel != null)
            objectivePanel.SetActive(true);

        HideAllMenus();

        // Trong Scene thu UI van de chuot hien
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void OpenPauseSettings()
    {
        if (!isPaused)
            return;

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (pauseSettingsPanel != null)
            pauseSettingsPanel.SetActive(true);
    }

    public void BackToPause()
    {
        if (!isPaused)
            return;

        if (pauseSettingsPanel != null)
            pauseSettingsPanel.SetActive(false);

        if (pausePanel != null)
            pausePanel.SetActive(true);
    }

    // ==========================
    // DEATH / RESPAWN
    // ==========================

    public void ShowDeath()
    {
        if (isComplete)
            return;

        isDead = true;
        isPaused = false;

        Time.timeScale = 0f;

        HideAllMenus();

        if (deathPanel != null)
            deathPanel.SetActive(true);

        if (objectivePanel != null)
            objectivePanel.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void RetryGame()
    {
        Time.timeScale = 1f;

        // Tam thoi reset giao dien khi chua co Map
        isDead = false;
        isPaused = false;
        isComplete = false;

        HideAllMenus();

        if (objectivePanel != null)
            objectivePanel.SetActive(true);
    }

    // ==========================
    // MISSION COMPLETE
    // ==========================

    public void ShowMissionComplete()
    {
        if (isDead)
            return;

        isComplete = true;
        isPaused = false;

        Time.timeScale = 0f;

        HideAllMenus();

        if (missionCompletePanel != null)
            missionCompletePanel.SetActive(true);

        if (objectivePanel != null)
            objectivePanel.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ContinueAfterMission()
    {
        Time.timeScale = 1f;

        // Chua co Map tiep theo nen chi an man hinh
        isComplete = false;

        HideAllMenus();

        if (objectivePanel != null)
            objectivePanel.SetActive(true);
    }

    // ==========================
    // OBJECTIVE UI
    // ==========================

    public void SetObjective(
        string description,
        int current,
        int total)
    {
        if (objectiveText != null)
            GameLanguage.SetText(objectiveText, description);

        if (objectiveProgress != null)
        {
            GameLanguage.SetText(objectiveProgress, "OBJECTIVE " +
                current.ToString("00") +
                " / " +
                total.ToString("00"));
        }
    }

    // ==========================
    // RETURN TO MAIN MENU
    // ==========================

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneManager.LoadScene(mainMenuSceneName);
    }

    // ==========================
    // DEMO BUTTONS IN INSPECTOR
    // ==========================

    [ContextMenu("TEST - Show Death")]
    public void TestDeath()
    {
        ShowDeath();
    }

    [ContextMenu("TEST - Mission Complete")]
    public void TestMissionComplete()
    {
        ShowMissionComplete();
    }

    [ContextMenu("TEST - Reset UI")]
    public void TestResetUI()
    {
        Time.timeScale = 1f;

        isPaused = false;
        isDead = false;
        isComplete = false;

        HideAllMenus();

        if (objectivePanel != null)
            objectivePanel.SetActive(true);
    }

}
