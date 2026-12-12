using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class IronDepthCircuit
{
    private static readonly string[] Signals = { "TRACTION", "COOLANT", "VENT", "INTERLOCK", "SENSOR", "RETURN" };
    private static string previousLayout;
    private readonly int[] destinations;
    private readonly int[] connected;
    private readonly bool[] faults;
    private readonly bool[] inspected;
    private bool passed;
    public int Count => destinations.Length;
    public int Seed { get; }
    public bool BreakerOn { get; private set; } = true;
    public bool Powered { get; private set; }
    public bool Diagnosed => Array.TrueForAll(inspected, result => result);
    public string Status { get; private set; } = "GRID OFFLINE · isolate the breaker";

    public IronDepthCircuit(GameDifficulty difficulty)
    {
        Seed = UnityEngine.Random.Range(0, int.MaxValue);
        var random = new System.Random(Seed);
        int count = difficulty == GameDifficulty.Easy ? 4 : 6;
        destinations = new int[count];
        connected = new int[count];
        faults = new bool[count];
        inspected = new bool[count];
        for (int i = 0; i < count; i++) destinations[i] = i;
        Shuffle(destinations, random);
        var order = (int[])destinations.Clone();
        Shuffle(order, random);
        for (int i = 0; i < (count == 4 ? 1 : 2); i++) faults[order[i]] = true;
        string layout = string.Join(",", destinations) + ":" + string.Join(",", faults);
        if (layout == previousLayout)
            (destinations[0], destinations[1]) = (destinations[1], destinations[0]);
        previousLayout = string.Join(",", destinations) + ":" + string.Join(",", faults);
        Array.Fill(connected, -1);
    }

    private static void Shuffle(int[] values, System.Random random)
    {
        for (int i = values.Length - 1; i > 0; i--)
        {
            int other = random.Next(i + 1);
            (values[i], values[other]) = (values[other], values[i]);
        }
    }

    public string SourceName(int index) => ((char)('A' + index)).ToString();
    public string Signal(int index) => Signals[index];
    public string RequiredSignal(int destination) => Signals[Array.IndexOf(destinations, destination)];
    public int Connection(int source) => connected[source];
    public bool WasInspected(int source) => inspected[source];
    public bool HasFault(int source) => faults[source];

    public void ToggleBreaker()
    {
        if (Powered) return;
        if (BreakerOn)
        {
            BreakerOn = false;
            Status = "BREAKER OFF · safe to service";
            return;
        }
        if (!passed) { Status = "BREAKER STATE INVALID · test the circuit first"; return; }
        BreakerOn = true;
        Powered = true;
        Status = "POWER RESTORED";
    }

    public void Probe(int source)
    {
        if (!CanService()) return;
        inspected[source] = true;
        Status = SourceName(source) + (faults[source] ? " · OPEN CIRCUIT" : " · PASS");
    }

    public bool Replace(int source, int spares)
    {
        if (!CanService()) return false;
        if (!inspected[source] || !faults[source]) { Status = "Select a diagnosed faulty cable."; return false; }
        if (spares <= 0) { Status = "Recover spare cable from storage."; return false; }
        faults[source] = false;
        Invalidate("REPLACEMENT FITTED · continuity pass");
        return true;
    }

    public void Connect(int source, int destination)
    {
        if (!CanService()) return;
        if (!Diagnosed || faults[source]) { Status = "WIRE FAULT · diagnose and repair the cables"; return; }
        if (Array.Exists(connected, current => current == destination) && connected[source] != destination)
        { Status = "Destination occupied · disconnect it first"; return; }
        connected[source] = destination;
        Invalidate("ROUTING UPDATED");
    }

    public void Disconnect(int destination)
    {
        if (!CanService()) return;
        int source = Array.IndexOf(connected, destination);
        if (source < 0) return;
        connected[source] = -1;
        Invalidate("CABLE DISCONNECTED");
    }

    public void ResetWiring()
    {
        if (!CanService()) return;
        Array.Fill(connected, -1);
        Invalidate("ROUTING RESET · diagnostics and repairs retained");
    }

    public void Test()
    {
        if (!CanService()) return;
        if (!Diagnosed || Array.Exists(faults, fault => fault)) { Invalidate("WIRE FAULT"); return; }
        if (Array.Exists(connected, destination => destination < 0)) { Invalidate("OPEN CONNECTION"); return; }
        for (int i = 0; i < Count; i++) if (connected[i] != destinations[i]) { Invalidate("WRONG ROUTING"); return; }
        passed = true;
        Status = "CIRCUIT TEST PASSED · restore main breaker";
    }

    private bool CanService()
    {
        if (!BreakerOn) return true;
        if (!Powered) Status = "BREAKER STATE INVALID · turn breaker OFF";
        return false;
    }

    private void Invalidate(string status)
    {
        passed = false;
        Status = status;
    }
}
