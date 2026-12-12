using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CharacterController))]
public sealed class IronDepthMission : MonoBehaviour
{
    private const float WalkSpeed = 4.35f;
    private const float SprintSpeed = 6f;
    private const float EyeHeight = 1.63f;
    private const float LookScale = .16f;
    private const float PitchLimit = 70f;

    public enum Site { RailwayLog, Multimeter, SpareCable, SourceSchematic, DestinationSchematic, Panel }
    private static readonly string[] Objectives =
    {
        "Investigate the abandoned railway", "Recover maintenance equipment", "Diagnose the electrical panel",
        "Repair and reconnect the circuit", "Open the blast door and reach the deep mine"
    };
    private static readonly string[] Actions =
    {
        "read railway log", "take multimeter", "take spare cable", "read source schematic", "read destination schematic", "access power panel"
    };

    private static GameDifficulty? handoff;
    public static void QueueDifficulty(GameDifficulty difficulty) => handoff = difficulty;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetHandoff() => handoff = null;

    [SerializeField] private Camera playerCamera;
    [SerializeField] private Canvas gameplayCanvas;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Transform start;
    [SerializeField] private BoxCollider finish;
    [SerializeField] private Transform[] sites;
    [SerializeField] private Transform blastDoor;
    [SerializeField] private Light[] restoredLights;
    [SerializeField] private Renderer panelLamp;
    [SerializeField] private UnityEvent wirePuzzleSolved = new UnityEvent();
    [SerializeField] private UnityEvent chapter02Completed = new UnityEvent();

    private CharacterController controller;
    private IronDepthInterface view;
    private bool journal, meter, cable, sourceRead, destinationRead;
    private int spareCount, selected = -1, stage;
    private int focused = -1;
    private bool continuityMode, completed, reloading;
    private float heading, pitch, doorHeight, stageTime;
    private Vector3 doorOrigin;
    private float jumpSpeed;
    public IronDepthCircuit Circuit { get; private set; }
    public GameDifficulty Difficulty { get; private set; }
    public int Stage => stage;
    public bool Completed => completed;
    public bool HasTools => meter && cable;
    public UnityEvent WirePuzzleSolved => wirePuzzleSolved;
    public UnityEvent Chapter02Completed => chapter02Completed;
    public int Spares => spareCount;
    public string SelectedCable => selected < 0 ? "—" : Circuit.SourceName(selected);

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        doorOrigin = blastDoor.localPosition;
        heading = transform.eulerAngles.y;
        view = new IronDepthInterface(gameplayCanvas.transform, settingsPanel, this);
        if (handoff.HasValue)
        {
            var difficulty = handoff.Value;
            handoff = null;
            Begin(difficulty);
        }
        else OpenModal(view.Setup);
    }

    private void Start() => SettingsRuntime.ApplySavedAudio();

    public void Begin(GameDifficulty difficulty)
    {
        if (Circuit != null) return;
        Time.timeScale = 1f;
        Difficulty = difficulty;
        Circuit = new IronDepthCircuit(difficulty);
        stageTime = Time.unscaledTime;
        sites[(int)Site.DestinationSchematic].gameObject.SetActive(Difficulty == GameDifficulty.Hard);
        CloseModal();
        Refresh();
    }

    private void OnDestroy()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Update()
    {
        var keys = Keyboard.current;
        if (keys == null || Circuit == null) return;
        if (SettingsRuntime.Pause)
        {
            if (settingsPanel != null && view.ActiveModal == settingsPanel) OpenModal(view.Pause);
            else if (view.ActiveModal != null) { if (!completed) CloseModal(); }
            else OpenModal(view.Pause);
            return;
        }
        if (view.ActiveModal != null) return;
        UpdateLook(Mouse.current);
        transform.rotation = Quaternion.Euler(0f, heading, 0f);
        Vector2 move = SettingsRuntime.Move;
        Vector3 input = new Vector3(move.x, 0f, move.y);
        float speed = SettingsRuntime.Run ? SprintSpeed : WalkSpeed;
        controller.Move((transform.TransformDirection(input.normalized) * speed +
            Vector3.up * SettingsRuntime.VerticalMovement(controller, ref jumpSpeed)) * Time.deltaTime);
        focused = FindSite(transform.position);
        view.SetPrompt(focused < 0 ? "" : "E  /  " + Actions[focused]);
        if (SettingsRuntime.Interact) TryInteractNearby();
    }

    private void UpdateLook(Mouse mouse)
    {
        if (mouse == null)
            return;
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            // The Editor can release capture on Escape or when Game View loses focus.
            if (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)
                LockLook();
            return;
        }

        Vector2 look = SettingsRuntime.MouseLook(mouse.delta.ReadValue(), LookScale);
        heading += look.x;
        pitch = Mathf.Clamp(pitch - look.y, -PitchLimit, PitchLimit);
    }

    private void LateUpdate()
    {
        SettingsRuntime.ApplyFov(playerCamera);
        view.ApplyHudSettings();
        playerCamera.transform.SetLocalPositionAndRotation(Vector3.up * EyeHeight, Quaternion.Euler(pitch, 0f, 0f));
        if (Circuit != null && Circuit.Powered)
        {
            doorHeight = Mathf.MoveTowards(doorHeight, 4.5f, Time.deltaTime * 2f);
            blastDoor.localPosition = doorOrigin + Vector3.up * doorHeight;
        }
        if (Circuit != null)
            view.Track(transform.position, heading, start.position, finish.transform.position, ObjectivePosition());
    }

    private int FindSite(Vector3 position)
    {
        int nearest = -1;
        float distance = 2.65f * 2.65f;
        for (int i = 0; i < sites.Length; i++)
        {
            if (!sites[i].gameObject.activeInHierarchy) continue;
            Vector3 delta = sites[i].position - position;
            delta.y = 0;
            if (delta.sqrMagnitude >= distance) continue;
            nearest = i;
            distance = delta.sqrMagnitude;
        }
        return nearest;
    }

    public bool TryInteractNearby()
    {
        int index = FindSite(transform.position);
        if (index < 0 || view.ActiveModal != null || Circuit == null) return false;
        Interact((Site)index);
        return true;
    }

    private void Interact(Site site)
    {
        switch (site)
        {
            case Site.RailwayLog:
                journal = true;
                Read("Railway incident log", "The blast door lost power when the distribution panel failed. Recover a multimeter and spare cable from maintenance storage. Isolate the main breaker before service.");
                break;
            case Site.Multimeter:
                meter = true;
                sites[(int)site].gameObject.SetActive(false);
                view.Notify("Multimeter recovered");
                break;
            case Site.SpareCable:
                cable = true;
                spareCount = Difficulty == GameDifficulty.Easy ? 1 : 2;
                sites[(int)site].gameObject.SetActive(false);
                view.Notify("Spare cable recovered");
                break;
            case Site.SourceSchematic:
                sourceRead = true;
                Read(Difficulty == GameDifficulty.Hard ? "Service record A · source signals" : "Maintenance schematic",
                    Schematic(true, Difficulty != GameDifficulty.Hard));
                break;
            case Site.DestinationSchematic:
                destinationRead = true;
                Read("Service record B · destination demands", Schematic(false, true));
                break;
            case Site.Panel:
                view.BuildCircuit(Circuit.Count);
                OpenModal(view.Panel);
                break;
        }
        Refresh();
    }

    public string Schematic(bool sources, bool destinations)
    {
        var doc = new System.Text.StringBuilder();
        if (sources)
        {
            doc.AppendLine("SOURCE / SIGNAL");
            for (int i = 0; i < Circuit.Count; i++) doc.AppendLine(Circuit.SourceName(i) + "   " + Circuit.Signal(i));
        }
        if (destinations)
        {
            if (sources) doc.AppendLine();
            doc.AppendLine("DESTINATION / REQUIRED SIGNAL");
            for (int i = 0; i < Circuit.Count; i++) doc.AppendLine("P" + (i + 1) + "   " + Circuit.RequiredSignal(i));
        }
        return doc.ToString();
    }

    private bool CanWork()
    {
        if (journal && HasTools) return true;
        view.SetStatus(journal ? "RECOVER MULTIMETER AND SPARE CABLE" : "READ THE RAILWAY LOG FIRST");
        return false;
    }

    public void ToggleMode()
    {
        continuityMode = !continuityMode;
        view.DisplayCircuit(Circuit, continuityMode, SelectedCable, spareCount);
        view.SetStatus(continuityMode ? "CONTINUITY MODE · click a source cable" : "ROUTING MODE · drag source to destination");
    }

    public void ClickSource(int index)
    {
        if (!CanWork() || !continuityMode) return;
        selected = index;
        Circuit.Probe(index);
        Refresh();
    }

    public void ReplaceCable()
    {
        if (!CanWork()) return;
        if (selected < 0) { view.SetStatus("Select a cable in continuity mode."); return; }
        if (Circuit.Replace(selected, spareCount)) spareCount--;
        Refresh();
    }

    public void Connect(int source, int destination)
    {
        if (!CanWork() || continuityMode) return;
        Circuit.Connect(source, destination);
        Refresh();
    }

    public void Disconnect(int destination)
    {
        if (!CanWork()) return;
        Circuit.Disconnect(destination);
        Refresh();
    }

    public void ResetWiring()
    {
        if (!CanWork()) return;
        Circuit.ResetWiring();
        Refresh();
    }

    public void TestCircuit()
    {
        if (!CanWork()) return;
        if (!sourceRead || (Difficulty == GameDifficulty.Hard && !destinationRead))
        {
            view.SetStatus("READ THE REQUIRED TECHNICAL RECORDS FIRST");
            return;
        }
        Circuit.Test();
        Refresh();
    }

    public void ToggleBreaker()
    {
        if (!CanWork()) return;
        bool hadPower = Circuit.Powered;
        Circuit.ToggleBreaker();
        if (!hadPower && Circuit.Powered)
        {
            foreach (var lamp in restoredLights) lamp.enabled = true;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(.18f, .83f, .47f));
            block.SetColor("_EmissionColor", new Color(.15f, 1.4f, .55f));
            panelLamp.SetPropertyBlock(block);
            view.Notify("Power restored · blast door opening");
            wirePuzzleSolved.Invoke();
        }
        Refresh();
    }

    public string Hint()
    {
        if (!SettingsRuntime.Hints) return "";
        float delay = Difficulty == GameDifficulty.Easy ? 0f : Difficulty == GameDifficulty.Normal ? 12f : 28f;
        if (Time.unscaledTime - stageTime < delay) return "Hint charging. Recheck local records.";
        if (!journal) return "Search the abandoned railway for the incident log.";
        if (!HasTools) return "Search maintenance storage for both service tools.";
        if (Circuit.BreakerOn && !Circuit.Powered) return "Isolate the main breaker before handling cables.";
        if (!Circuit.Diagnosed) return "Test continuity on each source cable.";
        for (int i = 0; i < Circuit.Count; i++) if (Circuit.HasFault(i)) return "Replace the diagnosed open circuits.";
        if (!sourceRead || (Difficulty == GameDifficulty.Hard && !destinationRead))
            return Difficulty == GameDifficulty.Hard ? "Locate both service records." : "Review the maintenance schematic.";
        if (Circuit.Status.StartsWith("CIRCUIT TEST PASSED", StringComparison.Ordinal)) return "Restore the main breaker.";
        return Difficulty == GameDifficulty.Easy ? "Match each source signal to the destination requiring it." : "Compare source and destination functions.";
    }

    private void Refresh()
    {
        int next = !journal ? 0 : !HasTools ? 1 : !Circuit.Diagnosed ? 2 : !Circuit.Powered ? 3 : !completed ? 4 : 5;
        if (next != stage) { stage = next; stageTime = Time.unscaledTime; }
        view.SetObjectives(Objectives, stage);
        view.SetTools(meter, spareCount, Circuit.Powered);
        view.DisplayCircuit(Circuit, continuityMode, SelectedCable, spareCount);
    }

    private Vector3 ObjectivePosition()
    {
        if (stage == 0) return sites[(int)Site.RailwayLog].position;
        if (stage == 1) return sites[(int)(!meter ? Site.Multimeter : Site.SpareCable)].position;
        if (stage == 3 && !sourceRead) return sites[(int)Site.SourceSchematic].position;
        if (stage == 3 && Difficulty == GameDifficulty.Hard && !destinationRead) return sites[(int)Site.DestinationSchematic].position;
        return stage >= 4 ? finish.transform.position : sites[(int)Site.Panel].position;
    }

    private void OnTriggerEnter(Collider other) => CheckEnd(other);
    private void OnTriggerStay(Collider other) => CheckEnd(other);

    private void CheckEnd(Collider other)
    {
        if (other != finish || completed || Circuit == null || stage != 4 || !Circuit.Powered || doorHeight < 4.45f)
            return;
        completed = true;
        Refresh();
        ChapterProgression.CompleteChapterTwo();
        Read("Mission complete", "The Iron Depth power grid is online.");
        chapter02Completed.Invoke();
    }

    private void Read(string title, string text)
    {
        view.SetDocument(title, text);
        OpenModal(view.Document);
    }

    internal void OpenModal(GameObject modal)
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        view.Show(modal);
    }

    public void CloseModal()
    {
        if (Circuit == null || completed) return;
        view.Show(null);
        LockLook();
    }

    private void LockLook()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void Restart()
    {
        if (reloading) return;
        reloading = true;
        SceneManager.LoadSceneAsync(gameObject.scene.path);
    }

    public void ReturnToMenu()
    {
        if (reloading) return;
        reloading = true;
        SceneManager.LoadSceneAsync("MainMenu");
    }
}
