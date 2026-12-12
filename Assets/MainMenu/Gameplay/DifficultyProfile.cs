using System;
using UnityEngine;

public enum GameDifficulty { Easy, Normal, Hard }
public enum DifficultyDetail { Minimal, Standard, Detailed }

[CreateAssetMenu(menuName = "Forest Mission/Difficulty Profile")]
public sealed class DifficultyProfile : ScriptableObject
{
    public const int KeypadSlots = 4;

    [Serializable]
    public sealed class CodeClue
    {
        [Range(1, KeypadSlots)] public int sceneSlot;
        public string label;
        public string routeLabel;
    }
    public GameDifficulty difficulty;
    [Min(0)] public float hintDelaySeconds = 60;
    public DifficultyDetail hintDetailLevel = DifficultyDetail.Standard;
    public bool showExactObjectiveMarkers;
    public bool showApproximateObjectiveArea = true;
    public bool highlightImportantInteractables;
    public bool showGeneratorStepAssistance;
    public bool showCodeClueAssistance;
    public DifficultyDetail questDescriptionDetail = DifficultyDetail.Standard;
    public bool autoRecordCluesInJournal;
    [TextArea] public string description;

    [Header("Security code")]
    [Tooltip("Array order is the order used to decode the gate. Scene Slot identifies the physical tag.")]
    public CodeClue[] clues;
    [TextArea] public string maintenancePageOne;
    [TextArea] public string codeHint;

    public bool HasSecondPage => difficulty == GameDifficulty.Hard;

    public string ReadPage(bool second)
    {
        if (difficulty == GameDifficulty.Easy)
            return maintenancePageOne;
        var route = Array.ConvertAll(clues, clue => clue.routeLabel);
        if (!HasSecondPage)
            return maintenancePageOne + " " + string.Join(" → ", route) + ".";
        return second
            ? route[2] + " follows " + route[1] + " immediately. " + route[3] + " is last."
            : maintenancePageOne + "\n\n" + route[0] + " is first. " + route[1] + " follows " + route[0] + " immediately.";
    }

    public bool TryValidateClueRules(out string error)
    {
        error = "Provide four clue entries in decoding order.";
        if (clues == null || clues.Length != KeypadSlots)
            return false;
        var slots = new System.Collections.Generic.HashSet<int>();
        var labels = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var routeLabels = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < clues.Length; i++)
        {
            var clue = clues[i];
            if (clue == null || string.IsNullOrWhiteSpace(clue.label) || string.IsNullOrWhiteSpace(clue.routeLabel) ||
                clue.sceneSlot < 1 || clue.sceneSlot > KeypadSlots || !slots.Add(clue.sceneSlot) ||
                !labels.Add(clue.label.Trim()) || !routeLabels.Add(clue.routeLabel.Trim()) ||
                HasFourDigits(clue.label) || HasFourDigits(clue.routeLabel))
            {
                error = "Use distinct physical slots 1–4 and distinct label and route names without a four-digit sequence.";
                return false;
            }
            if (difficulty == GameDifficulty.Easy && !string.Equals(clue.label, "Checkpoint 0" + (i + 1), StringComparison.OrdinalIgnoreCase))
            {
                error = "Easy clues must be labelled Checkpoint 01 through 04 in decoding order.";
                return false;
            }
        }
        if (string.IsNullOrWhiteSpace(maintenancePageOne) || string.IsNullOrWhiteSpace(codeHint) ||
            HasFourDigits(maintenancePageOne) || HasFourDigits(codeHint))
        {
            error = "Provide maintenance text and a hint without any four-digit sequence.";
            return false;
        }
        error = null;
        return true;
    }

    private static bool HasFourDigits(string value)
    {
        int consecutive = 0;
        foreach (char c in value)
        {
            consecutive = c >= '0' && c <= '9' ? consecutive + 1 : 0;
            if (consecutive == KeypadSlots) return true;
        }
        return false;
    }

    private void OnValidate()
    {
        if (!TryValidateClueRules(out string error))
            Debug.LogWarning(name + ": " + error, this);
    }
}
