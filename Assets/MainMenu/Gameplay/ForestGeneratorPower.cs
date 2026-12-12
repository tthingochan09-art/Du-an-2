using System;
using UnityEngine;

public sealed class ForestGeneratorPower : MonoBehaviour
{
    [SerializeField] private string[] startupSequence = { "ISOLATOR", "FUEL PUMP", "STARTER", "MAIN BREAKER" };
    [SerializeField] private Renderer statusLamp;
    [SerializeField] private Light[] stationLights;
    [SerializeField] private AudioSource startupAudio;
    private int switchIndex;
    private bool faulted;

    public event Action Changed;
    public bool FuseInstalled { get; private set; }
    public bool IsRunning { get; private set; }
    public string Status { get; private set; } = "OFFLINE · fuse socket empty";
    public string Procedure => string.Join("  →  ", startupSequence);
    public int AcceptedSwitchCount => switchIndex;
    public string NextInstruction => IsRunning ? "" : !FuseInstalled ? "Fit the spare fuse." :
        faulted ? "Press RESET to retry the sequence." :
        switchIndex < startupSequence.Length ? "Next switch: " + startupSequence[switchIndex] : "Press START GENERATOR.";

    private void Start() => SetLamp(false);

    public bool InstallFuse()
    {
        if (FuseInstalled)
            return false;
        FuseInstalled = true;
        Report("Fuse fitted · follow the maintenance procedure.");
        return true;
    }

    public void ThrowSwitch(string switchName)
    {
        if (IsRunning)
            return;
        if (!FuseInstalled) { Reject("Fit the spare fuse first."); return; }
        if (faulted) { Reject("Sequence fault · press RESET."); return; }
        if (switchIndex >= startupSequence.Length || startupSequence[switchIndex] != switchName)
        {
            faulted = true;
            Reject("Sequence fault · press RESET and check the maintenance procedure.");
            return;
        }
        switchIndex++;
        Report(switchIndex == startupSequence.Length
            ? "Startup interlocks ready · start generator."
            : "Interlocks accepted   " + switchIndex + " / " + startupSequence.Length);
    }

    public void StartGenerator()
    {
        if (IsRunning)
            return;
        if (!FuseInstalled || faulted || startupSequence.Length != 4 || switchIndex != startupSequence.Length)
        {
            Reject("Startup blocked · fit the fuse and complete the switch sequence.");
            return;
        }
        IsRunning = true;
        SetLamp(true);
        if (startupAudio != null && startupAudio.clip != null)
            startupAudio.Play();
        Report("ONLINE · output stable");
    }

    public void ResetSwitches()
    {
        if (IsRunning)
            return;
        switchIndex = 0;
        faulted = false;
        Report(FuseInstalled ? "Interlocks reset · ready." : "OFFLINE · fuse socket empty");
    }

    public void Reject(string message) => Report(message);
    private void Report(string message)
    {
        Status = message;
        Changed?.Invoke();
    }

    private void SetLamp(bool powered)
    {
        Color color = powered ? new Color32(112, 234, 161, 255) : new Color32(245, 73, 48, 255);
        if (statusLamp != null)
        {
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", color);
            properties.SetColor("_EmissionColor", color * 1.6f);
            statusLamp.SetPropertyBlock(properties);
        }
        foreach (var light in stationLights)
            light.color = color;
    }
}
