using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class ForestPasswordPuzzleController : MonoBehaviour
{
    [SerializeField] private CharacterController player;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform terminal;
    [SerializeField] private Transform gate;
    [SerializeField] private Renderer statusLamp;
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text prompt;
    [SerializeField] private TMP_Text digits;
    [SerializeField] private TMP_Text status;
    [SerializeField] private TMP_Text hint;
    [SerializeField] private GameObject mapOverlay;
    [SerializeField] private GameObject inventory;
    [SerializeField] private ForestMissionFlow mission;
    [SerializeField] private UnityEvent onPuzzleSolved = new UnityEvent();
    [SerializeField, Min(0.5f)] private float terminalRange = 3f;

    private string entry = "";
    private float pitch;
    private float yaw;
    private float jumpSpeed;
    private Vector3 gateClosed;
    private float gateTravel;
    private CursorLockMode previousLock;
    private bool previousCursor;
    private static readonly Key[] Digits = { Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
    private static readonly Key[] NumpadDigits = { Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };
    private bool TerminalIsOpen => panel != null && panel.activeSelf;
    public bool IsOpen => TerminalIsOpen || (mission != null && (mission.IsOpen || !mission.HasStarted));
    internal bool CanOpenInventory => !IsOpen && (mapOverlay == null || !mapOverlay.activeInHierarchy);
    internal bool CarriesSpareFuse => mission != null && mission.HasFuse;
    public bool IsGateOpen => gateTravel >= 3.59f;
    private bool HasPower => mission != null && mission.HasPower;
    public bool IsSolved => mission != null && mission.PasswordState?.PuzzleSolved == true;
    public UnityEvent OnPuzzleSolved => onPuzzleSolved;

    private void Start()
    {
        SettingsRuntime.ApplySavedAudio();
        SettingsRuntime.ApplyFov(playerCamera);
        gateClosed = gate.localPosition;
        yaw = player.transform.eulerAngles.y;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        PopupPresentation.PolishTerminal(panel);
        foreach (var button in panel.GetComponentsInChildren<Button>(true))
        {
            string key = button.name;
            button.onClick.AddListener(() => Press(key));
        }
        SetLamp();
        RefreshDigits();
    }

    private void Update()
    {
        var keys = Keyboard.current;
        bool near = Vector3.Distance(player.transform.position, terminal.position) <= terminalRange;
        bool blocked = Time.timeScale <= 0f || (mapOverlay != null && mapOverlay.activeInHierarchy) ||
            (inventory != null && inventory.activeInHierarchy);
        if (mission != null && !mission.HasStarted)
            return;
        string action = !IsOpen && !blocked && mission != null ? mission.GetPrompt(player.transform.position) : null;
        GameLanguage.SetText(prompt, action ?? "Press E to access terminal");
        prompt.transform.parent.gameObject.SetActive(!IsOpen && !blocked && (action != null || (near && !IsSolved)));
        if (keys == null)
            return;

        if (TerminalIsOpen)
        {
            if (!SettingsRuntime.Hints && hint != null && hint.text.Length != 0) GameLanguage.SetText(hint, "");
            if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)
                Submit();
            if (keys.backspaceKey.wasPressedThisFrame)
                Press("BACKSPACE");
            for (int i = 0; i < 10; i++)
            {
                if (keys[Digits[i]].wasPressedThisFrame || keys[NumpadDigits[i]].wasPressedThisFrame)
                    Press(i.ToString());
            }
            return;
        }

        if (blocked || IsOpen)
            return;
        if (mission != null && keys.jKey.wasPressedThisFrame && mission.OpenJournal())
            return;
        if (action != null && SettingsRuntime.Interact && mission.Interact())
            return;
        if (near && !IsSolved && SettingsRuntime.Interact)
        {
            Open();
            return;
        }

        if (Mouse.current != null && Mouse.current.rightButton.isPressed)
        {
            Vector2 delta = SettingsRuntime.MouseLook(Mouse.current.delta.ReadValue(), .16f);
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -70f, 70f);
        }
        player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Vector2 move = SettingsRuntime.Move;
        Vector3 direction = player.transform.TransformDirection(new Vector3(move.x, 0f, move.y).normalized);
        player.Move((direction * (SettingsRuntime.Run ? 6f : 4.35f) +
            Vector3.up * SettingsRuntime.VerticalMovement(player, ref jumpSpeed)) * Time.deltaTime);
    }

    private void LateUpdate()
    {
        SettingsRuntime.ApplyFov(playerCamera);
        if (SettingsRuntime.Pause)
        {
            if (TerminalIsOpen) Close();
            else if (mission != null) mission.Close();
        }
        playerCamera.transform.SetPositionAndRotation(player.transform.position + Vector3.up * 1.63f,
            Quaternion.Euler(pitch, yaw, 0f));
        AdvanceGate(Time.unscaledDeltaTime);
    }

    private void AdvanceGate(float elapsed)
    {
        gateTravel = Mathf.MoveTowards(gateTravel, IsSolved ? 3.6f : 0f, 3.2f * elapsed);
        gate.localPosition = gateClosed + Vector3.up * gateTravel;
    }

    public void Open()
    {
        if (IsOpen || IsSolved)
            return;
        previousLock = Cursor.lockState;
        previousCursor = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        entry = "";
        GameLanguage.SetText(hint, "");
        RefreshPowerStatus();
        RefreshDigits();
        panel.SetActive(true);
        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
    }

    public void Close()
    {
        if (!TerminalIsOpen)
            return;
        panel.SetActive(false);
        Cursor.lockState = previousLock;
        Cursor.visible = previousCursor;
        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
    }

    public void Press(string key)
    {
        if (!TerminalIsOpen)
            return;
        if (key == "CLOSE") { Close(); return; }
        if (IsSolved)
            return;
        if (key == "HINT") { if (SettingsRuntime.Hints && mission != null) GameLanguage.SetText(hint, mission.Hint(true)); return; }
        if (!HasPower) return;
        switch (key)
        {
            case "ENTER": Submit(); break;
            case "CLEAR": entry = ""; break;
            case "BACKSPACE":
                if (entry.Length > 0)
                    entry = entry.Substring(0, entry.Length - 1);
                break;
            default:
                if (key.Length == 1 && key[0] >= '0' && key[0] <= '9' && entry.Length < DifficultyProfile.KeypadSlots)
                    entry += key;
                break;
        }
        RefreshDigits();
    }

    private void Submit()
    {
        var state = mission == null ? null : mission.PasswordState;
        if (state == null || !state.CodeGenerated)
        {
            GameLanguage.SetText(status, "CONFIGURATION ERROR · NO ACTIVE CODE");
            return;
        }
        if (IsSolved || !HasPower)
            return;
        if (!state.TrySolve(entry))
        {
            GameLanguage.SetText(status, "ACCESS DENIED");
            status.color = new Color32(255, 125, 108, 255);
            if (mission != null && mission.Profile != null && mission.Profile.showCodeClueAssistance)
                if (SettingsRuntime.Hints) GameLanguage.SetText(hint, state.Hint);
            entry = "";
            RefreshDigits();
            return;
        }
        GameLanguage.SetText(status, "ACCESS GRANTED");
        status.color = new Color32(136, 235, 183, 255);
        SetLamp();
        onPuzzleSolved.Invoke();
    }

    private void RefreshDigits()
    {
        string value = entry.PadRight(DifficultyProfile.KeypadSlots, '_');
        GameLanguage.SetText(digits, string.Join("     ", System.Array.ConvertAll(value.ToCharArray(), c => c.ToString())));
    }

    public void RefreshPowerStatus()
    {
        if (IsSolved)
            return;
        GameLanguage.SetText(status, mission == null || mission.PasswordState == null ? "CONFIGURATION ERROR · NO ACTIVE CODE" :
            HasPower ? "POWER ONLINE · SECURITY LOCK" : "POWER OFFLINE · CHECK GENERATOR");
        status.color = new Color32(239, 186, 110, 255);
    }

    private void SetLamp()
    {
        var properties = new MaterialPropertyBlock();
        Color color = IsSolved ? new Color32(69, 231, 133, 255) : new Color32(245, 64, 42, 255);
        properties.SetColor("_BaseColor", color);
        properties.SetColor("_EmissionColor", color * 1.8f);
        statusLamp.SetPropertyBlock(properties);
    }

    private void OnDisable() => Close();
}
