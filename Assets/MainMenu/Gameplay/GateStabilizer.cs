using System;

public sealed class GateStabilizer
{
    public const int ModuleCount = 3;
    public static readonly string[] Modules = { "Hydraulic pump", "Cooling system", "Resonance regulator" };
    public static readonly string[] Parts = { "Drive coupling", "Coolant regulator valve", "Resonance sensor" };
    public static readonly string[] Units = { "bar", "L/min", "Hz" };
    public static readonly int[] Minimum = { 4, 20, 10 };
    public static readonly int[] Maximum = { 20, 80, 50 };
    private static readonly string[] TestErrors = { "PRESSURE OUT OF RANGE", "COOLANT FLOW INVALID", "RESONANCE UNSTABLE" };

    private readonly int[] targets = new int[ModuleCount];
    private readonly int[] settings = new int[ModuleCount];
    private int recovered, inventory, removed, repaired, tuned;

    public int Seed { get; }
    public GameDifficulty Difficulty { get; }
    public int Affected { get; }
    public bool LogRead { get; set; }
    public bool Diagnosed { get; private set; }
    public bool ManualA { get; set; }
    public bool ManualB { get; set; }
    public bool Isolated { get; private set; }
    public bool Passed { get; private set; }
    public bool Online { get; private set; }
    public string Status { get; private set; } = "SYSTEM OFFLINE";
    public bool Briefed => LogRead && Diagnosed;
    public bool AllRecovered => recovered == Affected;
    public bool AllRepaired => repaired == Affected;
    private bool ManualsRead => ManualA && (Difficulty != GameDifficulty.Hard || ManualB);

    public GateStabilizer(GameDifficulty difficulty, int seed)
    {
        Difficulty = difficulty;
        Seed = seed;
        var random = new Random(seed);
        Affected = difficulty == GameDifficulty.Easy ? 7 ^ (1 << random.Next(ModuleCount)) : 7;
        for (int i = 0; i < ModuleCount; i++)
            targets[i] = random.Next(Minimum[i] + 3, Maximum[i] - 2);
        ResetCalibration();
        Status = "SYSTEM OFFLINE";
    }

    public bool NeedsRepair(int index) => (Affected & Bit(index)) != 0;
    public bool HasPart(int index) => (inventory & Bit(index)) != 0;
    public bool PickedUp(int index) => (recovered & Bit(index)) != 0;
    public bool IsRemoved(int index) => (removed & Bit(index)) != 0;
    public bool IsRepaired(int index) => (repaired & Bit(index)) != 0;
    public bool IsTuned(int index) => (tuned & Bit(index)) != 0;
    public int Value(int index) => settings[index];
    public bool InRange(int index) => settings[index] == targets[index];
    public static int Bit(int index) => 1 << index;

    public void Diagnose()
    {
        Diagnosed = true;
        Status = "DIAGNOSTICS READY";
    }

    public bool Recover(int index)
    {
        if (!Briefed || !NeedsRepair(index) || PickedUp(index)) return false;
        recovered |= Bit(index);
        inventory |= Bit(index);
        Status = "REPLACEMENT PART RECOVERED";
        return true;
    }

    public void ToggleLockout()
    {
        if (Online) return;
        Isolated = !Isolated;
        Passed = false;
        Status = Isolated ? "SAFETY LOCKOUT ENGAGED" : "SAFETY LOCKOUT RELEASED";
    }

    public bool Remove(int module)
    {
        if (!CanService() || !NeedsRepair(module) || IsRepaired(module) || IsRemoved(module)) return false;
        if (!HasPart(module)) return Reject("PART MISSING");
        removed |= Bit(module);
        Status = "DAMAGED PART REMOVED";
        return true;
    }

    public bool Install(int module, int part)
    {
        if (!CanService()) return false;
        if (!IsRemoved(module) || IsRepaired(module)) return Reject("REMOVE THE DAMAGED PART FIRST");
        if (!HasPart(part)) return Reject("PART MISSING");
        if (module != part) return Reject("INCOMPATIBLE REPLACEMENT");
        inventory &= ~Bit(part);
        repaired |= Bit(module);
        Status = "REPLACEMENT INSTALLED";
        return true;
    }

    public void SetCalibration(int index, int value)
    {
        if (Online || !NeedsRepair(index)) return;
        int next = Math.Max(Minimum[index], Math.Min(Maximum[index], value));
        if (settings[index] == next) return;
        settings[index] = next;
        tuned &= (1 << index) - 1;
        Passed = false;
        Status = "CALIBRATION CHANGED";
    }

    public bool CommitCalibration(int index)
    {
        if (!CanService() || !NeedsRepair(index)) return false;
        if (!AllRepaired) return Reject("MODULE NOT REPAIRED");
        if (!ManualsRead) return Reject("READ THE SERVICE RECORDS");
        if ((Affected & ((1 << index) - 1) & ~tuned) != 0) return Reject("CALIBRATION ORDER INVALID");
        if (!InRange(index)) return Reject(TestErrors[index]);
        tuned |= Bit(index);
        Status = "CALIBRATION STEP VERIFIED";
        return true;
    }

    public void ResetCalibration()
    {
        if (Online) return;
        for (int i = 0; i < ModuleCount; i++) settings[i] = Minimum[i];
        tuned = 0;
        Passed = false;
        Status = "CALIBRATION RESET";
    }

    public bool RunTest()
    {
        if (Online) return false;
        Passed = false;
        if (!CanService()) return false;
        if (!AllRepaired) return Reject("MODULE NOT REPAIRED");
        if (!ManualsRead) return Reject("READ THE SERVICE RECORDS");
        for (int i = 0; i < ModuleCount; i++)
            if (NeedsRepair(i) && !InRange(i)) return Reject(TestErrors[i]);
        if (Difficulty == GameDifficulty.Hard && tuned != Affected)
            return Reject("CALIBRATION ORDER INVALID");
        Passed = true;
        Status = "SYSTEM TEST PASSED";
        return true;
    }

    public bool Restore()
    {
        if (Online) return false;
        if (!Passed || !Isolated) return Reject("PASS THE SYSTEM TEST FIRST");
        Isolated = false;
        Online = true;
        Status = "STABILIZER ONLINE";
        return true;
    }

    public string IncidentRecord()
    {
        string report = "Containment failed after a pressure surge. Diagnose the machine before collecting spares.";
        for (int i = 0; i < ModuleCount; i++)
            if (NeedsRepair(i)) report += "\n" + Modules[i] + " · " + Parts[i];
        return report;
    }

    public string ServiceRecord(bool secondPage)
    {
        bool hard = Difficulty == GameDifficulty.Hard;
        if (hard && secondPage)
            return "Finish with resonance after the coolant loop stabilizes." + "\n\n" + RecordLine(2, true);
        string report = "Isolate power before removing parts. Fit matching spares before calibration.";
        if (hard) report += "\n\nStart with hydraulic pressure, then set coolant flow.";
        for (int i = 0; i < (hard ? 2 : ModuleCount); i++)
            if (NeedsRepair(i)) report += "\n\n" + RecordLine(i, hard);
        return report;
    }

    private string RecordLine(int index, bool hard) => Modules[index] + " · " +
        (hard ? "Rated setpoint minus 2: " + (targets[index] + 2) : "Operating setpoint: " + targets[index]) + " " + Units[index];

    private bool CanService()
    {
        if (Online) return false;
        if (!Briefed) return Reject("READ THE INCIDENT LOG AND RUN DIAGNOSTICS");
        return Isolated || Reject("ENGAGE SAFETY LOCKOUT FIRST");
    }

    private bool Reject(string reason)
    {
        Status = reason;
        return false;
    }
}
