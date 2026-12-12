using System;
using System.Collections.Generic;

public static class PasswordCodeGenerator
{
    private static string previousCode;

    public static string Generate(GameDifficulty difficulty)
    {
        var digits = new char[DifficultyProfile.KeypadSlots];
        for (int i = 0; i < digits.Length; i++)
        {
            char digit;
            do
            {
                digit = (char)('0' + UnityEngine.Random.Range(0, 10));
            } while (difficulty == GameDifficulty.Easy && Array.IndexOf(digits, digit, 0, i) >= 0);
            digits[i] = digit;
        }

        if (new string(digits) == previousCode)
        {
            char replacement;
            do
            {
                replacement = (char)('0' + UnityEngine.Random.Range(0, 10));
            } while (replacement == digits[0] ||
                (difficulty == GameDifficulty.Easy && Array.IndexOf(digits, replacement, 1) >= 0));
            digits[0] = replacement;
        }
        return previousCode = new string(digits);
    }

    public static bool IsValidCode(string code)
    {
        if (code == null || code.Length != DifficultyProfile.KeypadSlots)
            return false;
        foreach (char digit in code)
            if (digit < '0' || digit > '9')
                return false;
        return true;
    }

#if UNITY_EDITOR
    public static void RecordEditorTestCode(string code) => previousCode = code;
#endif
}

public sealed class MissionPasswordState
{
    public readonly struct Clue
    {
        public int SceneSlot { get; }
        public string Label { get; }
        public char Digit { get; }
        public string PlateText => Label + "\n" + Digit;

        internal Clue(DifficultyProfile.CodeClue template, char digit)
        {
            SceneSlot = template.sceneSlot;
            Label = template.label;
            Digit = digit;
        }
    }

    public readonly struct ClueProgress
    {
        public int TagMask { get; }
        public int PageMask { get; }

        internal ClueProgress(int tagMask, int pageMask)
        {
            TagMask = tagMask;
            PageMask = pageMask;
        }
    }

    private readonly string firstPage;
    private readonly string secondPage;
    public string CurrentCode { get; }
    public GameDifficulty CurrentDifficulty { get; }
    public Guid MissionRunId { get; }
    public IReadOnlyList<Clue> ClueData { get; }
    public ClueProgress ClueReadState { get; private set; }
    public bool CodeGenerated => CurrentCode != null;
    public bool PuzzleSolved { get; private set; }
    public bool HasSecondPage => !string.IsNullOrEmpty(secondPage);
    public string Hint { get; }
    public bool AllCluesRead => ClueReadState.TagMask == (1 << ClueData.Count) - 1 &&
        ClueReadState.PageMask == (HasSecondPage ? 3 : 1);

    public MissionPasswordState(DifficultyProfile profile, string code)
    {
        if (!PasswordCodeGenerator.IsValidCode(code))
            throw new ArgumentException("A mission code must contain four ASCII digits.", nameof(code));

        CurrentCode = code;
        CurrentDifficulty = profile.difficulty;
        MissionRunId = Guid.NewGuid();
        firstPage = profile.ReadPage(false);
        secondPage = profile.HasSecondPage ? profile.ReadPage(true) : null;
        Hint = profile.codeHint;
        var clues = new Clue[code.Length];
        for (int i = 0; i < code.Length; i++)
            clues[i] = new Clue(profile.clues[i], code[i]);
        ClueData = Array.AsReadOnly(clues);
    }

    public string ReadPage(bool second) => second ? secondPage : firstPage;
    public bool HasReadClue(int index) => (ClueReadState.TagMask & (1 << index)) != 0;
    public bool HasReadPage(bool second) => (ClueReadState.PageMask & (second ? 2 : 1)) != 0;

    public bool MarkClueRead(int index)
    {
        if (HasReadClue(index))
            return false;
        ClueReadState = new ClueProgress(ClueReadState.TagMask | (1 << index), ClueReadState.PageMask);
        return true;
    }

    public bool MarkPageRead(bool second)
    {
        if ((second && !HasSecondPage) || HasReadPage(second))
            return false;
        ClueReadState = new ClueProgress(ClueReadState.TagMask, ClueReadState.PageMask | (second ? 2 : 1));
        return true;
    }

    public bool TrySolve(string entered)
    {
        if (PuzzleSolved || entered != CurrentCode)
            return false;
        PuzzleSolved = true;
        return true;
    }
}
