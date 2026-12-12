using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class ForestMissionFlow : MonoBehaviour
{
    public enum Objective { InvestigateOutpost, RecoverFuse, RestorePower, RecoverCode, ReachCave }
    public enum ObjectiveState { Locked, Active, Completed }
    public enum Interaction { Journal, Fuse, Generator, Procedure, Maintenance, Equipment, MaintenancePageTwo }
    public static readonly string[] ObjectiveIds =
    {
        "investigate_outpost", "recover_fuse", "restore_power", "recover_code", "unlock_gate_reach_cave"
    };
    private static readonly string[] Titles =
    {
        "Investigate the outpost", "Recover the missing fuse", "Restore generator power",
        "Recover the security code", "Unlock the gate and reach the cave"
    };

    private static readonly string[] ShortTitles =
        { "READ JOURNAL", "FIND FUSE", "RESTORE POWER", "RECOVER CODE", "REACH THE CAVE" };
    private static readonly string[] Guidance =
    {
        "Read the worker journal in the outpost.", "Check the supply shed for a spare fuse.",
        "Consult the procedure beside the generator.", "Read all four equipment tags and the maintenance log.",
        "Use the terminal, then follow the trail beyond the gate."
    };
    private const string JournalText = "The security gate is offline. The generator is missing its fuse. Replacement stock is stored in the supply shed.";

    [SerializeField] private ForestPasswordPuzzleController terminal;
    [SerializeField] private ForestGeneratorPower generator;
    [SerializeField] private QuestManager quest;
    [SerializeField] private Transform player;
    [SerializeField] private Transform gateTarget;
    [SerializeField] private Transform caveTarget;
    [SerializeField] private ForestMissionPoint[] points;
    [SerializeField] private ForestMissionPoint[] codePlates;
    [SerializeField] private ForestMissionPoint maintenancePageOne;
    [SerializeField] private ForestMissionPoint maintenancePageTwo;
    [SerializeField] private TMP_Text objectives;
    [SerializeField] private TMP_Text notification;
    [SerializeField] private TMP_Text terminalPower;
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text panelTitle;
    [SerializeField] private TMP_Text panelBody;
    [SerializeField] private TMP_Text panelHint;
    private ForestFieldLayout fieldLayout;
    [SerializeField] private GameObject generatorButtons;
    [SerializeField] private DifficultyManager difficulty;
    [SerializeField] private GameObject fuseHighlight;
    [SerializeField] private TMP_Text journalShortcut;
    [SerializeField, Min(0f)] private float hintCooldown = 2f;
    [SerializeField] private UnityEvent onDemoMissionCompleted = new UnityEvent();

    private bool journalRead;
    private bool reachedCave;
    private int stage;
    private float notifyUntil;
    private float nextHint;
    private CursorLockMode priorLock;
    private bool priorCursor;
    private ForestMissionPoint focused;
    private bool generatorOpen;
    private bool started;
    private bool procedureRead;
    private float lastProgress;
    private bool automaticHintShown;
    private bool hintsVisible = true;
    private int highestSwitchCount;

    public event Action<Objective, ObjectiveState> ObjectiveChanged;
    public UnityEvent DemoMissionCompleted => onDemoMissionCompleted;
    public bool HasFuse { get; private set; }
    public bool HasPower => generator.IsRunning;
    public bool IsOpen => panel != null && panel.activeSelf;
    public bool HasStarted => started;
    public DifficultyProfile Profile => difficulty == null ? null : difficulty.Profile;
    public MissionPasswordState PasswordState { get; private set; }
#if UNITY_EDITOR
    [Header("Password QA (Editor only)")]
    [SerializeField] private bool showCurrentCodeInEditor;
    [SerializeField] private string forceTestCode;
    [SerializeField, Tooltip("Display only. Enter forced codes in Force Test Code before Start Mission.")]
    private string qaCurrentCode;
#endif
    public Transform MapTarget { get; private set; }
    public bool TryGetMapArea(out Vector3 area)
    {
        area = Vector3.zero;
        if (!started || Profile == null || !Profile.showApproximateObjectiveArea || reachedCave)
            return false;
        var marker = stage == 3 ? maintenancePageOne.transform : MapTarget;
        if (marker == null)
            return false;
        area = new Vector3(0f, marker.position.y, Mathf.Round(marker.position.z / 6f) * 6f);
        return true;
    }
    public bool CaveDiscovered => terminal.IsSolved;
    public ObjectiveState GetState(Objective objective) =>
        !started ? ObjectiveState.Locked : (int)objective < stage ? ObjectiveState.Completed :
        (int)objective == stage ? ObjectiveState.Active : ObjectiveState.Locked;

    private void Awake()
    {
        if (gameObject.scene != UnityEngine.SceneManagement.SceneManager.GetActiveScene())
        {
            if (objectives != null)
                objectives.transform.parent.gameObject.SetActive(false);
            transform.root.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        generator.Changed += OnGeneratorChanged;
        terminal.OnPuzzleSolved.AddListener(OnGateUnlocked);
        foreach (var button in panel.GetComponentsInChildren<Button>(true))
        {
            string key = button.name;
            button.onClick.AddListener(() => Press(key));
        }
        if (difficulty == null)
            Debug.LogError("Forest Mission requires a DifficultyManager and a valid code profile.", this);
    }

    public bool StartNewMission(out string error)
    {
        error = null;
        if (started)
            return true;
        if (Profile == null)
        {
            error = "Select a difficulty profile before starting.";
            return false;
        }
        if (!Profile.TryValidateClueRules(out error) || !ValidateCodeLayout(out error))
            return false;

        string code;
#if UNITY_EDITOR
        if (!string.IsNullOrEmpty(forceTestCode))
        {
            if (!PasswordCodeGenerator.IsValidCode(forceTestCode))
            {
                error = "Force Test Code must contain exactly four ASCII digits.";
                return false;
            }
            code = forceTestCode;
            PasswordCodeGenerator.RecordEditorTestCode(code);
        }
        else
#endif
            code = PasswordCodeGenerator.Generate(Profile.difficulty);
        ApplyPasswordState(new MissionPasswordState(Profile, code));
        started = true;
        MarkProgress();
        if (fuseHighlight != null)
            fuseHighlight.SetActive(Profile != null && Profile.highlightImportantInteractables);
        if (journalShortcut != null)
            journalShortcut.gameObject.SetActive(Profile != null && Profile.autoRecordCluesInJournal);
        if (!quest.HasActiveQuest)
            quest.StartQuest("quest_01");
        UpdateDisplay();
        return true;
    }

    private void ApplyPasswordState(MissionPasswordState state)
    {
        PasswordState = state;
        foreach (var clue in state.ClueData)
            codePlates[clue.SceneSlot - 1].ConfigurePlate(clue.PlateText);
        maintenancePageOne.ConfigurePlate(state.HasSecondPage ? "TECHNICAL LOG\nPAGE A" :
            state.CurrentDifficulty == GameDifficulty.Easy ? "CHECKPOINT GUIDE" : "MAINTENANCE LOG\nRESTART ROUTE");
        maintenancePageTwo.ConfigurePlate("TECHNICAL LOG\nPAGE B");
        maintenancePageTwo.gameObject.SetActive(state.HasSecondPage);
#if UNITY_EDITOR
        UpdateQaReadout();
#endif
    }

#if UNITY_EDITOR
    private void OnValidate() => UpdateQaReadout();

    private void UpdateQaReadout() => qaCurrentCode = showCurrentCodeInEditor ? PasswordState?.CurrentCode : null;

    [ContextMenu("QA / Regenerate Code")]
    private void RegenerateCodeForQA()
    {
        if (!Application.isPlaying || !started || HasPower || PasswordState.PuzzleSolved ||
            PasswordState.ClueReadState.TagMask != 0 || PasswordState.ClueReadState.PageMask != 0)
        {
            Debug.LogWarning("Start a mission and regenerate before restoring power or reading any code clue.", this);
            return;
        }
        terminal.Close();
        ApplyPasswordState(new MissionPasswordState(Profile, PasswordCodeGenerator.Generate(Profile.difficulty)));
        MarkProgress();
        UpdateDisplay();
    }
#endif

    public bool ValidateCodeLayout(out string error)
    {
        error = "Bind four distinct equipment tags and both maintenance pages to the mission.";
        if (points == null || codePlates == null || codePlates.Length != DifficultyProfile.KeypadSlots ||
            maintenancePageOne == null || maintenancePageTwo == null || maintenancePageOne == maintenancePageTwo)
            return false;
        var unique = new System.Collections.Generic.HashSet<ForestMissionPoint> { maintenancePageOne, maintenancePageTwo };
        if (!maintenancePageOne.HasPlate || !maintenancePageTwo.HasPlate ||
            Array.IndexOf(points, maintenancePageOne) < 0 || Array.IndexOf(points, maintenancePageTwo) < 0)
            return false;
        foreach (var plate in codePlates)
            if (plate == null || !plate.HasPlate || !unique.Add(plate) || Array.IndexOf(points, plate) < 0)
                return false;
        error = null;
        return true;
    }

    public bool ValidateCurrentPassword(out string error)
    {
        var state = PasswordState;
        error = "No valid password exists for this mission run.";
        if (state == null || !PasswordCodeGenerator.IsValidCode(state.CurrentCode))
            return false;
        for (int i = 0; i < state.ClueData.Count; i++)
        {
            var clue = state.ClueData[i];
            if (clue.Digit != state.CurrentCode[i] || codePlates[clue.SceneSlot - 1].PlateText != GameLanguage.Translate(clue.PlateText))
            {
                error = "A physical clue does not match the current mission password.";
                return false;
            }
        }
        if (state.ReadPage(false).Contains(state.CurrentCode) || state.Hint.Contains(state.CurrentCode) ||
            (state.HasSecondPage && state.ReadPage(true).Contains(state.CurrentCode)))
        {
            error = "A document or hint exposes the complete password.";
            return false;
        }
        error = null;
        return true;
    }

    private void OnDestroy()
    {
        if (generator != null)
            generator.Changed -= OnGeneratorChanged;
        if (terminal != null)
            terminal.OnPuzzleSolved.RemoveListener(OnGateUnlocked);
    }

    private void Update()
    {
        if (notification.transform.parent.gameObject.activeSelf && Time.unscaledTime >= notifyUntil)
            notification.transform.parent.gameObject.SetActive(false);
        if (started && hintsVisible != SettingsRuntime.Hints)
        {
            hintsVisible = SettingsRuntime.Hints;
            UpdateDisplay();
            if (generatorOpen && IsOpen) ShowGenerator();
            if (!hintsVisible && panelHint != null) GameLanguage.SetText(panelHint, "");
            fieldLayout?.Refresh(false);
        }
        if (SettingsRuntime.Hints && started && !reachedCave && !automaticHintShown && Time.timeScale > 0f &&
            Profile != null && Time.time >= lastProgress + Profile.hintDelaySeconds && !terminal.IsOpen)
        {
            automaticHintShown = true;
            Notify(GetHintText(false));
        }
    }

    public string GetPrompt(Vector3 position)
    {
        focused = null;
        if (!started)
            return null;
        float nearest = 2.7f * 2.7f;
        foreach (var point in points)
        {
            if (!point.gameObject.activeInHierarchy)
                continue;
            Vector3 delta = point.transform.position - position;
            float distance = delta.x * delta.x + delta.z * delta.z;
            if (distance >= nearest)
                continue;
            focused = point;
            nearest = distance;
        }
        if (focused == null)
            return null;
        string action = focused.ActionLabel;
        if (focused.Kind == Interaction.Maintenance)
            action = PasswordState.HasSecondPage ? "read technical log A" :
                PasswordState.CurrentDifficulty == GameDifficulty.Easy ? "read checkpoint guide" : "read maintenance log";
        else if (focused.Kind == Interaction.Equipment && PasswordState.CurrentDifficulty == GameDifficulty.Easy)
            action = "inspect checkpoint marker";
        return "Press E to " + action;
    }

    public bool Interact()
    {
        if (!started || IsOpen || focused == null || !focused.gameObject.activeInHierarchy)
            return false;

        switch (focused.Kind)
        {
            case Interaction.Journal:
                if (!journalRead) MarkProgress();
                journalRead = true;
                Read("Worker journal", JournalText);
                break;
            case Interaction.Fuse:
                HasFuse = true;
                MarkProgress();
                focused.gameObject.SetActive(false);
                Notify("Spare fuse recovered");
                break;
            case Interaction.Generator:
                Read("Generator control panel", "", true);
                ShowGenerator();
                break;
            case Interaction.Procedure:
                if (!procedureRead) MarkProgress();
                procedureRead = true;
                Read("Generator startup procedure", "Fit the spare fuse, then isolate the line before priming the fuel. Crank the engine before connecting the load.\n\n" + generator.Procedure);
                break;
            case Interaction.Maintenance:
                ReadMaintenance(false);
                break;
            case Interaction.MaintenancePageTwo:
                ReadMaintenance(true);
                break;
            case Interaction.Equipment:
                for (int index = 0; index < PasswordState.ClueData.Count; index++)
                {
                    var clue = PasswordState.ClueData[index];
                    if (codePlates[clue.SceneSlot - 1] != focused)
                        continue;
                    if (PasswordState.MarkClueRead(index)) MarkProgress();
                    Read(PasswordState.CurrentDifficulty == GameDifficulty.Easy ? "Checkpoint marker" : "Equipment identification",
                        clue.Label + "\nSecurity digit   " + clue.Digit);
                    break;
                }
                break;
        }
        Evaluate();
        return true;
    }

    public bool ValidateClueAccess(out string error)
    {
        Physics.SyncTransforms();
        var locations = new System.Collections.Generic.List<ForestMissionPoint>(codePlates)
            { maintenancePageOne, maintenancePageTwo };
        Vector3 route = gateTarget.position - player.position;
        route.y = 0f;
        foreach (var point in locations)
        {
            Vector3 offset = point.transform.position - player.position;
            float along = Vector3.Dot(offset, route.normalized);
            if (along <= 0f || along >= route.magnitude || !HasClearApproach(point.transform.position))
            {
                error = point.name + " needs a walkable approach before the gate.";
                return false;
            }
        }
        error = null;
        return true;
    }

    private bool HasClearApproach(Vector3 target)
    {
        for (int angle = 0; angle < 360; angle += 45)
        {
            Vector3 position = target + Quaternion.Euler(0, angle, 0) * Vector3.forward * 1.6f;
            position.y = player.position.y;
            if (Physics.Raycast(position + Vector3.up * .7f, Vector3.down, out RaycastHit ground, 1.25f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                !Physics.CheckCapsule(ground.point + Vector3.up * .38f, ground.point + Vector3.up * 1.4f, .31f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return true;
        }
        return false;
    }

    private void ReadMaintenance(bool second)
    {
        if (PasswordState.MarkPageRead(second)) MarkProgress();
        string title = PasswordState.HasSecondPage ? (second ? "Technical log · Page B" : "Technical log · Page A") :
            PasswordState.CurrentDifficulty == GameDifficulty.Easy ? "Checkpoint guide" : "Maintenance log";
        Read(title, PasswordState.ReadPage(second));
    }

    private void Read(string title, string body, bool controlPanel = false)
    {
        priorLock = Cursor.lockState;
        priorCursor = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        generatorOpen = controlPanel;
        generatorButtons.SetActive(controlPanel);
        GameLanguage.SetText(panelTitle, title);
        if (fieldLayout == null)
        {
            fieldLayout = panel.AddComponent<ForestFieldLayout>();
            fieldLayout.Configure(panelTitle, panelBody, panelHint, (RectTransform)generatorButtons.transform);
        }
        GameLanguage.SetText(panelBody, body);
        if (panelHint != null)
            GameLanguage.SetText(panelHint, "");
        panel.SetActive(true);
        fieldLayout.Refresh(true);
    }

    public bool OpenJournal()
    {
        if (!started || IsOpen || Profile == null || !Profile.autoRecordCluesInJournal)
            return false;
        var record = new System.Text.StringBuilder();
        if (journalRead) record.AppendLine("Spare fuse → supply shed.");
        if (procedureRead) record.AppendLine(generator.Procedure);
        if (PasswordState.HasReadPage(false)) record.AppendLine(PasswordState.ReadPage(false));
        if (PasswordState.HasReadPage(true)) record.AppendLine(PasswordState.ReadPage(true));
        var found = new System.Collections.Generic.List<string>();
        for (int i = 0; i < PasswordState.ClueData.Count; i++)
            if (PasswordState.HasReadClue(i))
            {
                var clue = PasswordState.ClueData[i];
                found.Add(clue.Label + "  ·  " + clue.Digit);
            }
        found.Sort(StringComparer.Ordinal);
        foreach (string clue in found) record.AppendLine(clue);
        Read("Field journal", record.Length == 0 ? "Read a document or equipment tag to record it here." : record.ToString());
        return true;
    }

    public void Close()
    {
        if (!IsOpen)
            return;
        panel.SetActive(false);
        Cursor.lockState = priorLock;
        Cursor.visible = priorCursor;
    }

    public void Press(string key)
    {
        if (!IsOpen)
            return;
        if (key == "CLOSE") { Close(); return; }
        if (key == "HINT") { if (SettingsRuntime.Hints && panelHint != null) GameLanguage.SetText(panelHint, Hint(false)); fieldLayout?.Refresh(false); return; }
        if (!generatorOpen)
            return;
        switch (key)
        {
            case "FIT FUSE":
                if (!journalRead)
                    generator.Reject("Check the workers' outpost before servicing the generator.");
                else if (!HasFuse)
                    generator.Reject("A spare fuse is required.");
                else if (generator.InstallFuse())
                    HasFuse = false;
                break;
            case "RESET": generator.ResetSwitches(); break;
            case "START GENERATOR": generator.StartGenerator(); break;
            default: generator.ThrowSwitch(key); break;
        }
        ShowGenerator();
    }

    public string Hint(bool atTerminal)
    {
        if (!SettingsRuntime.Hints) return "";
        if (Profile != null)
        {
            float remaining = lastProgress + Profile.hintDelaySeconds - Time.time;
            if (remaining > 0f)
                return "Hint available in " + Mathf.CeilToInt(remaining) + " s without progress.";
            automaticHintShown = true;
            return GetHintText(atTerminal);
        }
        if (Time.unscaledTime < nextHint)
            return lastHint;
        nextHint = Time.unscaledTime + hintCooldown;
        return lastHint = GetHintText(atTerminal);
    }

    private string GetHintText(bool atTerminal)
    {
        if (Profile != null && (stage == 3 || (atTerminal && HasPower && !terminal.IsSolved)))
            return PasswordState.Hint;
        if (Profile != null && Profile.hintDetailLevel == DifficultyDetail.Minimal)
            return stage switch
            {
                0 => "Check the outpost.", 1 => "Look for spare stock.", 2 => "Look for service records.",
                3 => "Inspect the mining equipment.", _ => "Follow the trail."
            };
        if (atTerminal && HasPower)
            return "The maintenance log defines the equipment order.";
        if (Profile != null && Profile.hintDetailLevel == DifficultyDetail.Detailed && stage < Guidance.Length)
            return Guidance[stage];
        return stage switch
        {
            0 => "Check the abandoned workers' outpost.",
            1 => "The supply shed may contain replacement parts.",
            2 => "Read the generator startup procedure beside the control panel.",
            3 => "Inspect the equipment identification plates and the maintenance log.",
            _ => terminal.IsSolved ? "Follow the path beyond the gate to the cave." : "Return to the gate terminal."
        };
    }

    private string lastHint = "";

    private void MarkProgress()
    {
        lastProgress = Time.time;
        automaticHintShown = false;
    }

    private void ShowGenerator()
    {
        string body = generator.Status;
        if (SettingsRuntime.Hints && procedureRead && Profile != null && Profile.showGeneratorStepAssistance && !generator.IsRunning)
            body += "\n\n" + generator.NextInstruction;
        GameLanguage.SetText(panelBody, body);
        fieldLayout?.Refresh(false);
    }
    private void OnGeneratorChanged()
    {
        if (!started)
            return;
        if (generator.AcceptedSwitchCount > highestSwitchCount)
        {
            highestSwitchCount = generator.AcceptedSwitchCount;
            MarkProgress();
        }
        if (generatorOpen && IsOpen)
            ShowGenerator();
        if (HasPower && stage == 2)
            Notify("Generator online · terminal powered");
        terminal.RefreshPowerStatus();
        Evaluate();
    }

    private void OnGateUnlocked()
    {
        MarkProgress();
        Notify("Security gate unlocked · reach the cave");
        Evaluate();
    }

    public void ReachCave(Collider visitor)
    {
        if (!started || reachedCave || visitor.transform != player || !HasPower || !terminal.IsSolved || !terminal.IsGateOpen)
            return;
        reachedCave = true;
        Evaluate();
        if (stage != Titles.Length)
            return;
        quest?.CompleteCurrentQuest();
        ChapterProgression.CompleteChapterOne();
        onDemoMissionCompleted.Invoke();
    }

    private void Evaluate()
    {
        int next = !journalRead ? 0 :
            !HasFuse && !generator.FuseInstalled ? 1 :
            !HasPower ? 2 :
            !terminal.IsSolved && !PasswordState.AllCluesRead ? 3 :
            !reachedCave ? 4 : 5;
        int previous = stage;
        if (next > previous)
            MarkProgress();
        while (stage < next)
        {
            var completed = (Objective)stage;
            stage++;
            ObjectiveChanged?.Invoke(completed, ObjectiveState.Completed);
            if (stage < Titles.Length)
                ObjectiveChanged?.Invoke((Objective)stage, ObjectiveState.Active);
        }
        if (stage != previous && stage == 1)
            Notify("Worker journal read · find the spare fuse");
        else if (stage != previous && stage == 4 && !terminal.IsSolved)
            Notify("Code clues collected – return to terminal");
        UpdateDisplay();
    }

    private void Notify(string message)
    {
        GameLanguage.SetText(notification, message);
        notification.transform.parent.gameObject.SetActive(true);
        notifyUntil = Time.unscaledTime + 3.25f;
    }

    private void UpdateDisplay()
    {
        var text = new System.Text.StringBuilder();
        var detail = Profile == null ? DifficultyDetail.Detailed : Profile.questDescriptionDetail;
        var labels = detail == DifficultyDetail.Minimal ? ShortTitles : Titles;
        for (int i = 0; i < labels.Length; i++)
        {
            string prefix = i < stage ? "<color=#8AE1B5>[x]</color>" :
                i == stage ? "<color=#F0C486>[>]</color>" : "<color=#779099>[ ]</color>";
            if (detail == DifficultyDetail.Detailed || i <= stage)
                text.AppendLine(prefix + "  " + labels[i]);
        }
        if (SettingsRuntime.Hints && stage < Guidance.Length && detail == DifficultyDetail.Detailed)
            text.AppendLine("<color=#F0C486>" + (stage == 3 ? PasswordState.Hint : Guidance[stage]) + "</color>");
        if (stage == 4 && !terminal.IsSolved)
            text.AppendLine("<color=#F0C486>Return to the terminal</color>");
        if (stage == Titles.Length)
            text.AppendLine("<color=#8AE1B5>Cave entrance reached</color>");
        GameLanguage.SetText(objectives, text.ToString());
        GameLanguage.SetText(terminalPower, HasPower ? "ONLINE" : "OFFLINE");
        terminalPower.color = HasPower ? new Color32(140, 236, 178, 255) : new Color32(255, 149, 108, 255);
        MapTarget = stage switch
        {
            0 => FindPoint(Interaction.Journal),
            1 => FindPoint(Interaction.Fuse),
            2 => FindPoint(Interaction.Generator),
            3 when Profile != null && Profile.showCodeClueAssistance => NextClueTarget(),
            4 => terminal.IsSolved ? caveTarget : gateTarget,
            _ => null
        };
    }

    private Transform NextClueTarget()
    {
        for (int i = 0; i < PasswordState.ClueData.Count; i++)
            if (!PasswordState.HasReadClue(i))
                return codePlates[PasswordState.ClueData[i].SceneSlot - 1].transform;
        return !PasswordState.HasReadPage(false) ? maintenancePageOne.transform : maintenancePageTwo.transform;
    }

    private Transform FindPoint(Interaction kind) => Array.Find(points, point => point.Kind == kind)?.transform;
}
