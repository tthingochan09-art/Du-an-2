
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CampaignChapterController : MonoBehaviour
{
    // =====================================
    // CAMPAIGN VIEWS
    // =====================================

    [Header("Campaign Views")]
    public GameObject campaignView;
    public GameObject difficultyView;

    // =====================================
    // CHAPTER BUTTONS
    // =====================================

    [Header("Chapter Buttons")]
    public Button[] chapterButtons;

    [Header("Chapter Outlines")]
    public Outline[] chapterOutlines;

    [Header("Chapter Status Text")]
    public TMP_Text[] chapterStatusTexts;

    [Header("Chapter Unlock")]
    public bool[] chapterUnlocked =
    {
        true, false, false
    };

    // =====================================
    // DIFFICULTY SETTINGS
    // =====================================

    [Header("Difficulty")]
    public TMP_Dropdown difficultyDropdown;
    public TMP_Text difficultyChapterTitle;

    // =====================================
    // PLAY CHAPTER
    // =====================================

    [Header("Play Chapter")]
    public Button playChapterButton;

    // =====================================
    // OUTLINE COLORS
    // =====================================

    [Header("Outline Colors")]
    public Color selectedColor = Color.white;

    public Color hoverColor =
        new Color32(220, 220, 220, 255);

    public Color normalColor =
        new Color32(75, 75, 75, 255);

    // =====================================
    // START GAME TRANSITION
    // =====================================

    [Header("Start Game Transition")]
    public GameObject mainMenuCanvas;
    public CanvasGroup mainMenuCanvasGroup;

    [Range(0.1f, 3f)]
    public float startGameFadeDuration = 0.7f;

    // =====================================
    // PRIVATE VARIABLES
    // =====================================

    private int selectedChapter = -1;
    private int hoveredChapter = -1;
    private bool isStartingGame = false;

    private const string DifficultyPrefix =
        "ChapterDifficulty_";

    // =====================================
    // START
    // =====================================

    void Start()
    {
        // Chapter 01 luon duoc mo
        if (chapterUnlocked != null &&
            chapterUnlocked.Length > 0)
        {
            chapterUnlocked[0] = true;
        }

        // Dang ky su kien Difficulty Dropdown
        if (difficultyDropdown != null)
        {
            GameLanguage.RegisterOptions(difficultyDropdown);
            difficultyDropdown.onValueChanged.AddListener(
                SetDifficulty
            );
        }

        // Khoi tao giao dien Campaign
        ResetSelection();
    }

    // =====================================
    // SHOW CAMPAIGN VIEW
    // =====================================

    public void ShowCampaignView()
    {
        if (difficultyView != null)
        {
            difficultyView.SetActive(false);
        }

        if (campaignView != null)
        {
            campaignView.SetActive(true);
        }

        UpdateVisuals();
    }

    // =====================================
    // SELECT CHAPTER
    // =====================================

    public void SelectChapter(int index)
    {
        // Khong cho thao tac khi dang bat dau game
        if (isStartingGame)
            return;

        // Kiem tra Chapter hop le
        if (!IsValidIndex(index))
            return;

        // Chapter bi khoa thi khong duoc chon
        if (!IsUnlocked(index))
            return;

        selectedChapter = index;
        hoveredChapter = -1;

        // Tai Difficulty da luu
        if (difficultyDropdown != null &&
            difficultyDropdown.options.Count > 0)
        {
            int savedDifficulty = PlayerPrefs.GetInt(
                DifficultyPrefix + index,
                1
            );

            savedDifficulty = Mathf.Clamp(
                savedDifficulty,
                0,
                difficultyDropdown.options.Count - 1
            );

            difficultyDropdown.SetValueWithoutNotify(
                savedDifficulty
            );

            difficultyDropdown.RefreshShownValue();
        }

        // Cap nhat tieu de
        if (difficultyChapterTitle != null)
        {
            GameLanguage.SetText(difficultyChapterTitle, "CHAPTER " +
                (index + 1).ToString("00") +
                " - SELECT DIFFICULTY");
        }

        // An Campaign
        if (campaignView != null)
        {
            campaignView.SetActive(false);
        }

        // Hien Difficulty
        if (difficultyView != null)
        {
            difficultyView.SetActive(true);
        }

        if (playChapterButton != null)
        {
            playChapterButton.interactable = true;
        }

        UpdateVisuals();
    }

    // =====================================
    // BACK TO CAMPAIGN
    // =====================================

    public void BackToCampaign()
    {
        if (isStartingGame)
            return;

        selectedChapter = -1;
        hoveredChapter = -1;

        ShowCampaignView();

        if (playChapterButton != null)
        {
            playChapterButton.interactable = false;
        }
    }

    // =====================================
    // SAVE DIFFICULTY
    // =====================================

    public void SetDifficulty(int difficultyIndex)
    {
        if (selectedChapter < 0)
            return;

        if (difficultyDropdown == null)
            return;

        if (difficultyDropdown.options.Count == 0)
            return;

        difficultyIndex = Mathf.Clamp(
            difficultyIndex,
            0,
            difficultyDropdown.options.Count - 1
        );

        PlayerPrefs.SetInt(
            DifficultyPrefix + selectedChapter,
            difficultyIndex
        );

        PlayerPrefs.Save();
    }

    // =====================================
    // CHAPTER HOVER
    // =====================================

    public void SetHovered(int index, bool hovering)
    {
        if (isStartingGame)
            return;

        if (!IsValidIndex(index))
            return;

        if (hovering)
        {
            hoveredChapter = index;
        }
        else if (hoveredChapter == index)
        {
            hoveredChapter = -1;
        }

        UpdateVisuals();
    }

    // =====================================
    // VALIDATE CHAPTER
    // =====================================

    bool IsValidIndex(int index)
    {
        return chapterButtons != null &&
               index >= 0 &&
               index < chapterButtons.Length;
    }

    bool IsUnlocked(int index)
    {
        if (index == 1)
            return ChapterProgression.ChapterTwoUnlocked;
        if (index == 2)
            return ChapterProgression.ChapterThreeUnlocked;
        return chapterUnlocked != null &&
               index >= 0 &&
               index < chapterUnlocked.Length &&
               chapterUnlocked[index];
    }

    // =====================================
    // UPDATE CHAPTER OUTLINES
    // =====================================

    void UpdateVisuals()
    {
        if (chapterButtons == null)
            return;

        for (int i = 0; i < chapterButtons.Length; i++)
        {
            // Giup Chapter bi khoa van nhan Hover
            if (chapterButtons[i] != null)
            {
                chapterButtons[i].interactable = true;
            }

            bool unlocked = IsUnlocked(i);
            bool selected = i == selectedChapter;
            bool hovered = i == hoveredChapter;

            // Doi mau Outline
            if (chapterOutlines != null &&
                i < chapterOutlines.Length &&
                chapterOutlines[i] != null)
            {
                Outline outline = chapterOutlines[i];

                outline.enabled = true;

                if (selected)
                {
                    outline.effectColor = selectedColor;
                }
                else if (hovered)
                {
                    outline.effectColor = hoverColor;
                }
                else
                {
                    outline.effectColor = normalColor;
                }
            }

            // Trang thai LOCKED / UNLOCKED
            if (chapterStatusTexts != null &&
                i < chapterStatusTexts.Length &&
                chapterStatusTexts[i] != null)
            {
                GameLanguage.SetText(chapterStatusTexts[i], unlocked ? "UNLOCKED" : "LOCKED");

                chapterStatusTexts[i].color =
                    unlocked
                    ? Color.white
                    : new Color32(150, 150, 150, 255);
            }
        }
    }

    // =====================================
    // PLAY SELECTED CHAPTER
    // =====================================

    public void PlaySelectedChapter()
    {
        if (isStartingGame)
            return;

        if (!IsUnlocked(selectedChapter))
            return;

        if (mainMenuCanvas == null ||
            mainMenuCanvasGroup == null)
        {
            Debug.LogError(
                "Campaign: Chua gan Canvas MainMenu!"
            );
            return;
        }

        // Luu Difficulty truoc khi bat dau
        int difficulty = 1;

        if (difficultyDropdown != null)
        {
            difficulty = difficultyDropdown.value;
        }

        PlayerPrefs.SetInt(
            DifficultyPrefix + selectedChapter,
            difficulty
        );

        PlayerPrefs.Save();

        StartCoroutine(StartGameTransition());
    }

    // =====================================
    // FADE OUT MAIN MENU
    // =====================================

    private IEnumerator StartGameTransition()
    {
        isStartingGame = true;

        // Khong cho bam nut khi dang Fade
        mainMenuCanvasGroup.interactable = false;
        mainMenuCanvasGroup.blocksRaycasts = false;

        float elapsed = 0f;
        float startAlpha = mainMenuCanvasGroup.alpha;

        while (elapsed < startGameFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / startGameFadeDuration
            );

            // Hieu ung muot
            t = Mathf.SmoothStep(0f, 1f, t);

            mainMenuCanvasGroup.alpha =
                Mathf.Lerp(startAlpha, 0f, t);

            yield return null;
        }

        mainMenuCanvasGroup.alpha = 0f;

        // Tat toan bo Canvas MainMenu
        mainMenuCanvas.SetActive(false);

        isStartingGame = false;
    }

    // =====================================
    // RESET CAMPAIGN SELECTION
    // =====================================

    public void ResetSelection()
    {
        if (isStartingGame)
            return;

        selectedChapter = -1;
        hoveredChapter = -1;

        ShowCampaignView();

        if (playChapterButton != null)
        {
            playChapterButton.interactable = false;
        }
    }

    // =====================================
    // CLEAN UP
    // =====================================

    void OnDestroy()
    {
        if (difficultyDropdown != null)
        {
            difficultyDropdown.onValueChanged.RemoveListener(
                SetDifficulty
            );
        }
    }
}
