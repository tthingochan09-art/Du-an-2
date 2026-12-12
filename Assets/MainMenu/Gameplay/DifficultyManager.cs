using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class DifficultyManager : MonoBehaviour
{
    private const string Preference = "TestUI.ForestMission.Difficulty";
    private static GameDifficulty? pendingMenuSelection;

    [SerializeField] private DifficultyProfile[] profiles;
    [SerializeField] private ForestMissionFlow mission;
    [SerializeField] private GameObject setup;
    [SerializeField] private Button[] choices;
    [SerializeField] private Button startButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private TMP_Text description;
    [SerializeField] private Behaviour[] setupInput;

    private int selected;
    private bool started;
    private bool reloading;
    private GameDifficulty? menuSelection;
    private bool[] restoreInput;
    public DifficultyProfile Profile { get; private set; }
    public bool HasStarted => started;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearMenuSelection() => pendingMenuSelection = null;

    public static void UseChapterMenu(string label)
    {
        if (System.Enum.TryParse(label, true, out GameDifficulty difficulty) &&
            difficulty >= GameDifficulty.Easy && difficulty <= GameDifficulty.Hard)
            pendingMenuSelection = difficulty;
    }

    private void Awake()
    {
        if (gameObject.scene != SceneManager.GetActiveScene())
            return;

        menuSelection = pendingMenuSelection;
        pendingMenuSelection = null;
        selected = Mathf.Clamp((int)(menuSelection ?? (GameDifficulty)PlayerPrefs.GetInt(Preference, (int)GameDifficulty.Normal)), 0, 2);
        setup.SetActive(!menuSelection.HasValue);
        if (!menuSelection.HasValue)
            LockSetupInput();
    }

    private void LockSetupInput()
    {
        if (restoreInput != null)
            return;
        restoreInput = new bool[setupInput.Length];
        for (int i = 0; i < setupInput.Length; i++)
        {
            restoreInput[i] = setupInput[i].enabled;
            setupInput[i].enabled = false;
        }
    }

    private void Start()
    {
        var card = (RectTransform)startButton.transform.parent;
        var heading = card.Find("MissionTitle").GetComponent<TMP_Text>();
        var caption = card.Find("SetupLabel").GetComponent<TMP_Text>();
        card.sizeDelta = new Vector2(620, 570);
        PopupPresentation.Widen(card);
        PopupPresentation.StyleSetup(card, heading, choices, startButton);
        PopupPresentation.Place(caption.rectTransform, 38, 24, 544, 27);
        caption.alignment = TextAlignmentOptions.Center;
        caption.color = PopupPresentation.Ash;
        PopupPresentation.Place(heading.rectTransform, 38, 55, 544, 78);
        for (int i = 0; i < choices.Length; i++)
            PopupPresentation.Place((RectTransform)choices[i].transform, 38, 150 + i * 65, 544, 47);
        PopupPresentation.Place(description.rectTransform, 38, 343, 544, 120);
        description.alignment = TextAlignmentOptions.Center;
        description.color = PopupPresentation.Ash;
        description.textWrappingMode = TextWrappingModes.Normal;
        PopupPresentation.Place((RectTransform)startButton.transform, 38, 481, 544, 49);

        for (int i = 0; i < choices.Length; i++)
        {
            int index = i;
            choices[i].onClick.AddListener(() => Select(index));
        }
        startButton.onClick.AddListener(Begin);
        restartButton.onClick.AddListener(RestartMission);
        Select(selected);
        if (menuSelection.HasValue)
            Begin();
    }

    public void Select(int index)
    {
        if (started || index < 0 || index >= 3)
            return;
        selected = index;
        GameLanguage.SetText(description, profiles != null && index < profiles.Length && profiles[index] != null
            ? profiles[index].description : "Configuration error. Difficulty profile is missing.");
        for (int i = 0; i < choices.Length; i++)
            choices[i].image.color = i == selected ? PopupPresentation.SetupSelectedColor : PopupPresentation.SetupButtonColor;
    }

    public void Begin()
    {
        if (started)
            return;

        if (!ValidateConfiguration(out string error))
        {
            ShowConfigurationError(error);
            return;
        }

        Profile = profiles[selected];
        if (!mission.StartNewMission(out error))
        {
            Profile = null;
            ShowConfigurationError(error);
            return;
        }
        started = true;
        PlayerPrefs.SetInt(Preference, (int)Profile.difficulty);
        PlayerPrefs.Save();
        setup.SetActive(false);
        if (restoreInput != null)
            for (int i = 0; i < setupInput.Length; i++)
                setupInput[i].enabled = restoreInput[i];
    }

    private void ShowConfigurationError(string error)
    {
        Debug.LogError("Forest mission configuration: " + error, this);
        GameLanguage.SetText(description, "Configuration error. " + error);
        setup.SetActive(true);
        LockSetupInput();
    }

    public bool ValidateConfiguration(out string error)
    {
        error = "Assign Easy, Normal and Hard profiles in that order.";
        if (profiles == null || profiles.Length != 3)
            return false;
        for (int i = 0; i < profiles.Length; i++)
        {
            var profile = profiles[i];
            if (profile == null || (int)profile.difficulty != i)
                return false;
            if (!profile.TryValidateClueRules(out error))
            {
                error = profile.name + ": " + error;
                return false;
            }
            error = "Assign Easy, Normal and Hard profiles in that order.";
        }
        if (mission == null)
        {
            error = "Assign ForestMissionFlow.";
            return false;
        }
        return mission.ValidateCodeLayout(out error);
    }

    [ContextMenu("Validate security code profiles and clue placement")]
    private void ValidateInEditor()
    {
        if (!ValidateConfiguration(out string error) ||
            (mission.HasStarted ? !mission.ValidateCurrentPassword(out error) : !mission.ValidateClueAccess(out error)))
            Debug.LogWarning("Forest mission configuration: " + error, this);
        else
            Debug.Log("Forest security profiles and clue approaches are valid.", this);
    }

    public void RestartMission()
    {
        if (!started || reloading)
            return;
        reloading = true;
        Time.timeScale = 1f;
        SceneManager.LoadSceneAsync(gameObject.scene.path, LoadSceneMode.Single);
    }
}
