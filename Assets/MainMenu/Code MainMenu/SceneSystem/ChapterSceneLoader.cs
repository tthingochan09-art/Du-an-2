
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ChapterSceneLoader : MonoBehaviour
{
    [Header("GAMEPLAY SCENE")]
    [SerializeField]
    private string gameplaySceneName = "GameplayUI_Test";
    [SerializeField] private string chapterTwoSceneName = "Map02_TheIronDepth";
    private const string ChapterThreeScene = "Map03_ThePurgatoryGate";

    [Header("DIFFICULTY DROPDOWN")]
    [SerializeField]
    private TMP_Dropdown difficultyDropdown;

    [Header("FADE TRANSITION")]
    [SerializeField]
    private float fadeOutDuration = 0.8f;

    [SerializeField]
    private float blackScreenDuration = 0.3f;

    [SerializeField]
    private float fadeInDuration = 1.2f;

    public static int SelectedChapter = 1;
    public static string SelectedDifficulty = "Easy";

    private CanvasGroup fadeGroup;
    private bool isTransitioning = false;

    private void Awake()
    {
        CreateFadeUI();
    }

    // ==========================
    // TAO LOP PHU MAU DEN
    // ==========================

    private void CreateFadeUI()
    {
        GameObject canvasObject =
            new GameObject("SceneFadeCanvas");

        canvasObject.transform.SetParent(
            transform, false
        );

        Canvas canvas =
            canvasObject.AddComponent<Canvas>();

        canvas.renderMode =
            RenderMode.ScreenSpaceOverlay;

        canvas.sortingOrder = 1000;

        canvasObject.AddComponent<CanvasScaler>();
        canvasObject.AddComponent<GraphicRaycaster>();

        fadeGroup =
            canvasObject.AddComponent<CanvasGroup>();

        GameObject imageObject =
            new GameObject("BlackFadeImage");

        imageObject.transform.SetParent(
            canvasObject.transform, false
        );

        RectTransform rect =
            imageObject.AddComponent<RectTransform>();

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image =
            imageObject.AddComponent<Image>();

        image.color = Color.black;
        image.raycastTarget = true;

        fadeGroup.alpha = 0f;
        fadeGroup.interactable = false;
        fadeGroup.blocksRaycasts = false;
    }

    // ==========================
    // CHON CHAPTER
    // ==========================

    public void SelectChapter1()
    {
        SelectedChapter = 1;
    }

    public void SelectChapter2()
    {
        SelectedChapter = 2;
    }

    public void SelectChapter3()
    {
        SelectedChapter = 3;
    }

    // ==========================
    // NHAN PLAY CHAPTER
    // ==========================

    public void PlaySelectedChapter()
    {
        if (difficultyDropdown == null || difficultyDropdown.options.Count == 0)
        {
            Debug.LogError(
                "Chua gan DifficultyDropdown!"
            );
            return;
        }

        BeginChapter(SelectedChapter, ((GameDifficulty)Mathf.Clamp(difficultyDropdown.value, 0, 2)).ToString());
    }

    public void ContinueChapterOne()
    {
        int saved = Mathf.Clamp(PlayerPrefs.GetInt("ChapterDifficulty_0", (int)GameDifficulty.Normal), 0, 2);
        BeginChapter(1, ((GameDifficulty)saved).ToString());
    }

    private void BeginChapter(int chapter, string difficulty)
    {
        if (isTransitioning)
            return;
        if (chapter == 2 && !ChapterProgression.ChapterTwoUnlocked)
            return;
        if (chapter == 3 && !ChapterProgression.ChapterThreeUnlocked)
            return;
        if (chapter < 1 || chapter > 3)
        {
            Debug.LogWarning($"No playable scene is configured for Chapter {chapter:00}.", this);
            return;
        }

        string sceneName = chapter == 1 ? gameplaySceneName : chapter == 2 ? chapterTwoSceneName : ChapterThreeScene;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                "Chapter scene is unavailable in the active Build Profile: " + sceneName, this
            );
            return;
        }

        SelectedChapter = chapter;
        SelectedDifficulty = difficulty;
        StartCoroutine(LoadGameplayWithFade(sceneName));
    }

    // ==========================
    // CHUYEN SCENE CO FADE
    // ==========================

    private IEnumerator LoadGameplayWithFade(string sceneName)
    {
        isTransitioning = true;

        fadeGroup.blocksRaycasts = true;

        // BUOC 1: MENU TOI DAN
        yield return StartCoroutine(
            FadeScreen(0f, 1f, fadeOutDuration)
        );

        // BUOC 2: TAI GAMEPLAY
        if (SelectedChapter == 2 && System.Enum.TryParse(SelectedDifficulty, true, out GameDifficulty difficulty))
            IronDepthMission.QueueDifficulty(difficulty);
        else if (SelectedChapter == 3 && System.Enum.TryParse(SelectedDifficulty, true, out GameDifficulty gateDifficulty))
            PurgatoryGateMission.QueueDifficulty(gateDifficulty);
        else if (sceneName == "GameplayUI_Test")
            DifficultyManager.UseChapterMenu(SelectedDifficulty);
        AsyncOperation operation =
            SceneManager.LoadSceneAsync(sceneName);

        if (operation == null)
        {
            Debug.LogError("Khong the tai Gameplay Scene.");

            yield return StartCoroutine(
                FadeScreen(1f, 0f, fadeInDuration)
            );

            fadeGroup.blocksRaycasts = false;
            isTransitioning = false;
            yield break;
        }

        // Only the dedicated loader and its fade overlay survive the scene switch.
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        while (!operation.isDone)
        {
            yield return null;
        }

        // Doi 1 frame de Scene moi hien thi
        yield return null;

        // BUOC 3: GIU MAN HINH DEN
        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, blackScreenDuration)
        );

        // BUOC 4: GAMEPLAY HIEN DAN
        yield return StartCoroutine(
            FadeScreen(1f, 0f, fadeInDuration)
        );

        Destroy(gameObject);
    }

    // ==========================
    // HAM FADE MAN HINH
    // ==========================

    private IEnumerator FadeScreen(
        float startAlpha,
        float endAlpha,
        float duration)
    {
        float time = 0f;

        duration = Mathf.Max(0.01f, duration);

        fadeGroup.alpha = startAlpha;

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                time / duration
            );

            // SmoothStep: chuyen canh mem hon
            t = t * t * (3f - 2f * t);

            fadeGroup.alpha = Mathf.Lerp(
                startAlpha,
                endAlpha,
                t
            );

            yield return null;
        }

        fadeGroup.alpha = endAlpha;
    }
}
