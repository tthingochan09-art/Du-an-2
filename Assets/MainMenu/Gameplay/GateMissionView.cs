using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static IronDepthInterface;

internal sealed class GateMissionView
{
    private static readonly Color32 Paper = new(220, 228, 235, 255);
    private static readonly Color32 Lavender = new(192, 165, 244, 255);
    private static readonly Color32 Gold = new(236, 168, 99, 255);
    private static readonly Color32 Metal = new(44, 56, 70, 255);
    private static readonly string[] Goals =
    {
        "Investigate the failed stabilizer", "Recover replacement components", "Repair the stabilizer modules",
        "Calibrate the containment system", "Open the bulkhead and reach the gate"
    };

    private readonly PurgatoryGateMission mission;
    private readonly TMP_Text status, selection, reading, lockoutText, inventory, quest, prompt, notice, hint;
    private readonly Button[] modules = new Button[GateStabilizer.ModuleCount], spares = new Button[GateStabilizer.ModuleCount];
    private readonly Button calibrationStep, restore, hintButton;
    private readonly Slider calibration;
    private readonly CanvasGroup hud;
    private readonly RectTransform routePlayer, routeObjective;
    private readonly IronDepthDocumentLayout recordLayout;
    private readonly GameObject crosshair;
    private int module, spare;
    private bool updatingCalibration;
    private float hideNoticeAt;
    public GameObject Setup { get; }
    public GameObject Pause { get; }
    public GameObject Panel { get; }
    public GameObject Record { get; }
    public GameObject Active { get; private set; }

    internal GateMissionView(Transform canvas, GameObject existingSettings, PurgatoryGateMission mission)
    {
        this.mission = mission;
        var overlay = Rect(canvas, "Gate mission HUD", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        overlay.anchorMax = Vector2.one;
        hud = overlay.gameObject.AddComponent<CanvasGroup>();
        hud.blocksRaycasts = false;
        var map = Frame(overlay, "Map03 route", Vector2.up, Vector2.up, new Vector2(28, -28), new Vector2(282, 100));
        Label(map, "Kharvoss deep route", 14, -8, 254, 30, 19, Lavender);
        var rail = Frame(map, "Route rail", Vector2.up, Vector2.up, new Vector2(18, -56), new Vector2(242, 3), Metal);
        routePlayer = Frame(rail, "Player marker", Vector2.zero, Vector2.one * .5f, Vector2.zero, new Vector2(10, 10), Lavender);
        routeObjective = Frame(rail, "Objective marker", Vector2.zero, Vector2.one * .5f, Vector2.zero, new Vector2(7, 16), Gold);
        Label(map, "START", 14, -74, 110, 18, 13, Paper);
        Label(map, "GATE", 166, -74, 98, 18, 13, Paper, TextAlignmentOptions.Right);

        var tracker = Frame(overlay, "QuestUI", Vector2.one, Vector2.one, new Vector2(-28, -28), new Vector2(460, 208));
        Label(tracker, "THE LAST STABILIZER", 16, -10, 424, 33, 21, Lavender);
        quest = Copy(tracker, "", 16, -54, 424, 145, 17);
        var pack = Frame(overlay, "Quest inventory", Vector2.zero, Vector2.zero, new Vector2(28, 28), new Vector2(420, 68));
        Label(pack, "REPLACEMENT PARTS", 12, -6, 396, 25, 17, Lavender);
        inventory = Copy(pack, "", 12, -32, 396, 32, 15);
        crosshair = Frame(overlay, "Crosshair", Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(4, 4), Paper).gameObject;
        var promptFrame = Frame(overlay, "Interaction prompt", new Vector2(.5f, .25f), Vector2.one * .5f,
            Vector2.zero, new Vector2(600, 42));
        prompt = Label(promptFrame, "", 10, 0, 580, 42, 18, Paper, TextAlignmentOptions.Center);
        var toast = Frame(overlay, "Mission notification", new Vector2(.5f, .82f), Vector2.one * .5f,
            Vector2.zero, new Vector2(640, 45));
        notice = Label(toast, "", 10, 0, 620, 45, 19, Gold, TextAlignmentOptions.Center);
        toast.gameObject.SetActive(false);

        var setupBackdrop = Modal(canvas, "Gate difficulty", 620, 382, out var setup);
        Setup = setupBackdrop.gameObject;
        var setupHeading = Label(setup, "THE PURGATORY GATE", 38, -35, 544, 70, 40, Paper);
        Label(setup, "Select a service procedure", 38, -108, 544, 37, 22,
            PopupPresentation.Ash, TextAlignmentOptions.Center);
        var setupChoices = new[]
        {
            Button(setup, "Easy", 38, -158, 544, 50, () => mission.Begin(GameDifficulty.Easy)),
            Button(setup, "Normal", 38, -223, 544, 50, () => mission.Begin(GameDifficulty.Normal)),
            Button(setup, "Hard", 38, -288, 544, 50, () => mission.Begin(GameDifficulty.Hard))
        };
        PopupPresentation.StyleSetup(setup, setupHeading, setupChoices);

        Pause = PopupPresentation.BuildPause(canvas, existingSettings, mission.Open, mission.Close,
            mission.ReturnToMenu, mission.Restart);

        recordLayout = BuildDocument(canvas, "Service document", mission.Close);
        Record = recordLayout.gameObject;

        Panel = Modal(canvas, "Containment stabilizer", 1090, 720, out var card).gameObject;
        PopupPresentation.Dress(card);
        PopupPresentation.Title(Label(card, "CONTAINMENT STABILIZER CONTROL", 26, -25, 1038, 47, 28, Lavender));
        Label(card, "SYSTEM STATUS", 26, -82, 250, 32, 16, Gold);
        status = Label(card, "", 280, -81, 784, 32, 20, Paper);
        Label(card, "MODULE DIAGNOSTICS", 26, -126, 770, 28, 17, Lavender);
        Button(card, "RUN DIAGNOSTICS", 826, -119, 238, 45, () => Change(m => m.Diagnose()));
        for (int i = 0; i < GateStabilizer.ModuleCount; i++)
        {
            int index = i;
            modules[i] = Button(card, "", 26 + i * 350, -174, 338, 49, () =>
            {
                module = index;
                mission.Refresh();
            });
        }
        selection = Label(card, "", 26, -233, 1038, 39, 22, Paper);
        Label(card, "REPLACEMENT PARTS", 26, -290, 1038, 24, 17, Lavender);
        for (int i = 0; i < GateStabilizer.ModuleCount; i++)
        {
            int index = i;
            spares[i] = Button(card, GateStabilizer.Parts[i], 26 + i * 350, -323, 338, 43, () =>
            {
                spare = index;
                mission.Refresh();
            });
        }
        Button(card, "REMOVE DAMAGED PART", 26, -377, 274, 44, () => Change(m => m.Remove(module)));
        Button(card, "INSTALL SELECTED PART", 312, -377, 270, 44, () => Change(m => m.Install(module, spare)));
        var power = Button(card, "", 594, -377, 470, 44, () => Change(m => m.ToggleLockout()));
        lockoutText = power.GetComponentInChildren<TMP_Text>(true);

        Label(card, "CALIBRATION", 26, -444, 330, 32, 18, Lavender);
        reading = Label(card, "", 329, -442, 735, 34, 19, Paper);
        calibration = BuildSlider(card);
        calibration.onValueChanged.AddListener(value =>
        {
            if (!updatingCalibration) Change(m => m.SetCalibration(module, Mathf.RoundToInt(value)));
        });
        calibrationStep = Button(card, "VERIFY CALIBRATION STEP", 748, -486, 316, 42, () => Change(m => m.CommitCalibration(module)));
        Button(card, "TEST SYSTEM", 26, -552, 174, 48, () => Change(m => m.RunTest()));
        Button(card, "RESET CALIBRATION", 212, -552, 228, 48, () => Change(m => m.ResetCalibration()));
        restore = Button(card, "RESTORE POWER", 452, -552, 250, 48, mission.Restore);
        hintButton = Button(card, "HINT", 714, -552, 126, 48, () => GameLanguage.SetText(hint, mission.Hint()));
        Button(card, "CLOSE", 852, -552, 212, 48, mission.Close);
        hint = Copy(card, "", 26, -616, 1038, 67, 18);
        PopupPresentation.BoundLabels(card);
    }

    private static TMP_Text Copy(Transform parent, string value, float x, float y, float w, float h, float size)
    {
        var label = Label(parent, value, x, y, w, h, size, Paper, TextAlignmentOptions.TopLeft);
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Truncate;
        return label;
    }

    private static Slider BuildSlider(Transform card)
    {
        var track = Frame(card, "Calibration slider", Vector2.up, Vector2.up, new Vector2(26, -491), new Vector2(704, 32), Metal);
        track.GetComponent<Image>().raycastTarget = true;
        var handleArea = Rect(track, "Handle area", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        handleArea.anchorMax = Vector2.one;
        var handle = Frame(handleArea, "Handle", Vector2.zero, Vector2.one * .5f, Vector2.zero, new Vector2(14, 32), Lavender);
        var slider = track.gameObject.AddComponent<Slider>();
        slider.wholeNumbers = true;
        slider.handleRect = handle;
        slider.targetGraphic = handle.GetComponent<Image>();
        return slider;
    }

    private void Change(Action<GateStabilizer> action)
    {
        action(mission.Machine);
        mission.Refresh();
    }

    internal void Show(GameObject target)
    {
        if (Active != null) Active.SetActive(false);
        Active = target;
        if (target != null)
        {
            target.SetActive(true);
            target.transform.SetAsLastSibling();
        }
        SetPrompt("");
        if (target == Panel)
        {
            hintButton.interactable = SettingsRuntime.Hints;
            if (!hintButton.interactable) GameLanguage.SetText(hint, "");
        }
    }

    internal void SetPrompt(string text)
    {
        GameLanguage.SetText(prompt, text);
        prompt.transform.parent.gameObject.SetActive(text.Length > 0);
    }

    internal void ShowNotice(string text)
    {
        GameLanguage.SetText(notice, text);
        notice.transform.parent.gameObject.SetActive(true);
        hideNoticeAt = Time.unscaledTime + 3f;
    }

    internal void Track(float playerZ, float objectiveZ)
    {
        routePlayer.anchoredPosition = new Vector2(Mathf.Clamp01(playerZ / mission.GateDistance) * 242, 2);
        routeObjective.anchoredPosition = new Vector2(Mathf.Clamp01(objectiveZ / mission.GateDistance) * 242, 2);
        if (notice.transform.parent.gameObject.activeSelf && Time.unscaledTime > hideNoticeAt)
            notice.transform.parent.gameObject.SetActive(false);
    }

    internal void RefreshHudOptions()
    {
        hud.alpha = SettingsRuntime.HudOpacity;
        if (quest.transform.parent.gameObject.activeSelf != SettingsRuntime.Objectives)
            quest.transform.parent.gameObject.SetActive(SettingsRuntime.Objectives);
        if (crosshair.activeSelf != SettingsRuntime.Crosshair) crosshair.SetActive(SettingsRuntime.Crosshair);
    }

    internal void SetRecord(string title, string body) => recordLayout.SetContent(title, body);

    internal void Refresh(GateStabilizer machine, int stage)
    {
        GameLanguage.SetText(status, machine.Status);
        status.color = machine.Online || machine.Passed ? new Color32(112, 225, 168, 255) : Paper;
        GameLanguage.SetText(lockoutText, machine.Isolated ? "SAFETY LOCKOUT ENGAGED" : "ENGAGE SAFETY LOCKOUT");
        string goals = "", parts = "";
        for (int i = 0; i < GateStabilizer.ModuleCount; i++)
        {
            bool available = machine.HasPart(i);
            string state = !machine.Diagnosed ? "UNTESTED" : !machine.NeedsRepair(i) ? "SERVICEABLE" :
                machine.IsRepaired(i) ? "REPAIRED" : machine.IsRemoved(i) ? "SOCKET EMPTY" : "DAMAGED MODULE";
            GameLanguage.SetText(modules[i].GetComponentInChildren<TMP_Text>(true), GateStabilizer.Modules[i]);
            modules[i].image.color = module == i ? PopupPresentation.SetupSelectedColor : PopupPresentation.SetupButtonColor;
            if (module == i) GameLanguage.SetText(selection, GateStabilizer.Modules[i] + " · " + state);
            spares[i].interactable = available && !machine.Online;
            spares[i].image.color = spare == i && available ? PopupPresentation.SetupSelectedColor : PopupPresentation.SetupButtonColor;
            if (available) parts += (parts.Length == 0 ? "" : " · ") + GateStabilizer.Parts[i];
        }
        for (int i = 0; i < Goals.Length; i++)
            goals += (i < stage ? "[x] " : i == stage ? "[>] " : "[ ] ") + Goals[i] + "\n";
        GameLanguage.SetText(quest, goals);
        GameLanguage.SetText(inventory, parts.Length == 0 ? "NO SPARES IN INVENTORY" : parts);
        updatingCalibration = true;
        calibration.minValue = GateStabilizer.Minimum[module];
        calibration.maxValue = GateStabilizer.Maximum[module];
        calibration.SetValueWithoutNotify(machine.Value(module));
        updatingCalibration = false;
        calibration.interactable = machine.NeedsRepair(module) && !machine.Online;
        calibrationStep.gameObject.SetActive(machine.Difficulty == GameDifficulty.Hard);
        calibrationStep.interactable = !machine.Online;
        restore.interactable = machine.Passed && !machine.Online;
        string value = machine.Value(module) + " " + GateStabilizer.Units[module];
        if (machine.Difficulty == GameDifficulty.Easy && machine.NeedsRepair(module))
            value += machine.InRange(module) ? " · IN RANGE" : " · OUT OF RANGE";
        if (machine.IsTuned(module)) value += " · VERIFIED";
        GameLanguage.SetText(reading, value);
    }
}
