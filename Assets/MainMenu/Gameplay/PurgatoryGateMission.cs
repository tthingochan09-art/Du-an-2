using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CharacterController))]
public sealed class PurgatoryGateMission : MonoBehaviour
{
    public enum Site { Journal, Diagnostics, Coupling, Valve, Sensor, ServiceA, ServiceB, Stabilizer }

    [SerializeField] private Camera playerCamera;
    [SerializeField] private Canvas canvas;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Transform[] sites;
    [SerializeField] private Transform bulkhead;
    [SerializeField] private Transform[] damagedParts, installedParts;
    [SerializeField] private Light[] statusLights;
    [SerializeField] private BoxCollider finalEncounter;
    [SerializeField] private UnityEvent stabilizerRestored = new();
    [SerializeField] private UnityEvent gateReached = new();

    private static GameDifficulty? queuedDifficulty;
    private CharacterController controller;
    private GateMissionView view;
    private Vector3 doorClosed;
    private float doorTravel, yaw, pitch, jumpSpeed;
    private bool reached, loading;
    private float hintAt;
    public GateStabilizer Machine { get; private set; }
    public int Stage => Machine == null || !Machine.Briefed ? 0 : !Machine.AllRecovered ? 1 :
        !Machine.AllRepaired ? 2 : !Machine.Passed && !Machine.Online ? 3 : reached ? 5 : 4;
    public bool ReachedGate => reached;
    public UnityEvent StabilizerRestored => stabilizerRestored;
    public UnityEvent GateReached => gateReached;
    internal float GateDistance => finalEncounter.transform.position.z;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetQueue() => queuedDifficulty = null;

    public static void QueueDifficulty(GameDifficulty difficulty) => queuedDifficulty = difficulty;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        doorClosed = bulkhead.localPosition;
        yaw = transform.eulerAngles.y;
        view = new GateMissionView(canvas.transform, settingsPanel, this);
        if (queuedDifficulty.HasValue)
        {
            GameDifficulty difficulty = queuedDifficulty.Value;
            queuedDifficulty = null;
            Begin(difficulty);
        }
        else Open(view.Setup);
    }

    private void Start() => SettingsRuntime.ApplySavedAudio();

    public void Begin(GameDifficulty difficulty)
    {
        if (Machine != null) return;
        Time.timeScale = 1f;
        _ = SettingsRuntime.Move;
        Machine = new GateStabilizer(difficulty, Random.Range(0, int.MaxValue));
        for (int i = 0; i < GateStabilizer.ModuleCount; i++)
        {
            sites[(int)Site.Coupling + i].gameObject.SetActive(Machine.NeedsRepair(i));
            statusLights[i].enabled = Machine.NeedsRepair(i);
        }
        sites[(int)Site.ServiceB].gameObject.SetActive(difficulty == GameDifficulty.Hard);
        Refresh();
        Close();
    }

    private void Update()
    {
        SettingsRuntime.ApplyFov(playerCamera);
        view.RefreshHudOptions();
        if (Machine == null) return;
        AnimateDoor();
        if (SettingsRuntime.Pause)
        {
            if (view.Active == settingsPanel) Open(view.Pause);
            else if (view.Active != null) Close();
            else Open(view.Pause);
            return;
        }
        if (view.Active != null) return;

        var mouse = Mouse.current;
        if (mouse != null)
        {
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                var look = SettingsRuntime.MouseLook(mouse.delta.ReadValue(), .16f);
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, -70f, 70f);
            }
            else if (mouse.leftButton.wasPressedThisFrame) LockCursor();
        }
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        Vector2 move = SettingsRuntime.Move;
        Vector3 direction = transform.TransformDirection(new Vector3(move.x, 0, move.y).normalized);
        controller.Move((direction * (SettingsRuntime.Run ? 6f : 4.35f) +
            Vector3.up * SettingsRuntime.VerticalMovement(controller, ref jumpSpeed)) * Time.deltaTime);

        int near = NearestSite();
        view.SetPrompt(near < 0 ? "" : "Press E to interact" + " · " + SiteName((Site)near));
        if (near >= 0 && SettingsRuntime.Interact) Interact((Site)near);
        view.Track(transform.position.z, ObjectiveZ());
        if (!reached && Machine.Online && doorTravel >= 6.9f &&
            finalEncounter.bounds.Contains(transform.position + Vector3.up * .4f))
        {
            reached = true;
            gateReached.Invoke();
            Refresh();
            view.ShowNotice("Purgatory Gate reached");
        }
    }

    private void LateUpdate() => playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);

    private void AnimateDoor()
    {
        if (!Machine.Online || doorTravel >= 7f) return;
        doorTravel = Mathf.MoveTowards(doorTravel, 7f, 2.6f * Time.deltaTime);
        bulkhead.localPosition = doorClosed + Vector3.up * doorTravel;
    }

    private int NearestSite()
    {
        int closest = -1;
        float threshold = 3.1f * 3.1f;
        for (int i = 0; i < sites.Length; i++)
        {
            if (!sites[i].gameObject.activeInHierarchy) continue;
            Vector3 offset = sites[i].position - transform.position;
            offset.y = 0;
            if (offset.sqrMagnitude >= threshold) continue;
            threshold = offset.sqrMagnitude;
            closest = i;
        }
        return closest;
    }

    internal void Interact(Site site)
    {
        switch (site)
        {
            case Site.Journal:
                Machine.LogRead = true;
                Read("Stabilizer incident log", Machine.IncidentRecord());
                break;
            case Site.Diagnostics:
            case Site.Stabilizer:
                Open(view.Panel);
                break;
            case Site.ServiceA:
                Machine.ManualA = true;
                Read("Stabilizer service record A", Machine.ServiceRecord(false));
                break;
            case Site.ServiceB:
                Machine.ManualB = true;
                Read("Stabilizer service record B", Machine.ServiceRecord(true));
                break;
            default:
                if (Machine.Recover((int)site - (int)Site.Coupling))
                {
                    sites[(int)site].gameObject.SetActive(false);
                    view.ShowNotice("REPLACEMENT PART RECOVERED");
                }
                else if (!Machine.Briefed)
                    view.ShowNotice("READ THE INCIDENT LOG AND RUN DIAGNOSTICS");
                break;
        }
        Refresh();
    }

    private void Read(string title, string text)
    {
        view.SetRecord(title, text);
        Open(view.Record);
    }

    private static string SiteName(Site site) => site switch
    {
        Site.Journal => "Stabilizer incident log",
        Site.Diagnostics => "Diagnostics panel",
        Site.ServiceA => "Stabilizer service record A",
        Site.ServiceB => "Stabilizer service record B",
        Site.Stabilizer => "Containment stabilizer",
        _ => GateStabilizer.Parts[(int)site - (int)Site.Coupling]
    };

    private float ObjectiveZ()
    {
        if (!Machine.LogRead) return sites[(int)Site.Journal].position.z;
        if (!Machine.Diagnosed) return sites[(int)Site.Diagnostics].position.z;
        for (int i = 0; i < GateStabilizer.ModuleCount; i++)
            if (Machine.NeedsRepair(i) && !Machine.PickedUp(i)) return sites[(int)Site.Coupling + i].position.z;
        if (Machine.Online) return GateDistance;
        if (Machine.AllRepaired && !Machine.ManualA) return sites[(int)Site.ServiceA].position.z;
        if (Machine.AllRepaired && Machine.Difficulty == GameDifficulty.Hard && !Machine.ManualB)
            return sites[(int)Site.ServiceB].position.z;
        return sites[(int)Site.Stabilizer].position.z;
    }

    internal void Refresh()
    {
        if (Machine == null) return;
        for (int i = 0; i < GateStabilizer.ModuleCount; i++)
        {
            damagedParts[i].gameObject.SetActive(Machine.NeedsRepair(i) && !Machine.IsRemoved(i));
            installedParts[i].gameObject.SetActive(!Machine.NeedsRepair(i) || Machine.IsRepaired(i));
        }
        view.Refresh(Machine, Stage);
    }

    internal void Restore()
    {
        if (Machine.Restore())
        {
            foreach (Light indicator in statusLights)
            {
                indicator.enabled = true;
                indicator.color = new Color(.27f, .95f, .55f);
            }
            stabilizerRestored.Invoke();
        }
        Refresh();
    }

    internal string Hint()
    {
        if (!SettingsRuntime.Hints) return "";
        if (Time.unscaledTime < hintAt) return "Hint recharging";
        hintAt = Time.unscaledTime + (Machine.Difficulty == GameDifficulty.Hard ? 20 : 4);
        return Stage switch
        {
            0 => "Read the incident log and diagnose the machine.",
            1 when Machine.Difficulty == GameDifficulty.Easy => "Follow the amber markers to the spares beside the main rails.",
            1 => "Look for marked spare cases beside the route.",
            2 => "Isolate power and match each spare to its socket.",
            3 when Machine.Difficulty == GameDifficulty.Hard => "Compare both service records before committing calibration.",
            3 => "Use the service record to calibrate the repaired modules.",
            _ => "Restore power after the successful test."
        };
    }

    internal void Open(GameObject modal)
    {
        view.Show(modal);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    internal void Close()
    {
        view.Show(null);
        LockCursor();
    }

    private static void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    internal void Restart()
    {
        if (loading) return;
        loading = true;
        QueueDifficulty(Machine.Difficulty);
        SceneManager.LoadSceneAsync(gameObject.scene.path);
    }

    internal void ReturnToMenu()
    {
        if (loading) return;
        loading = true;
        SceneManager.LoadSceneAsync("MainMenu");
    }
}
