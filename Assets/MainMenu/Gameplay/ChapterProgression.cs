using UnityEngine;

public static class ChapterProgression
{
    private const string ChapterOneKey = "TestUI.Progression.Chapter01Complete";
    private const string ChapterTwoKey = "TestUI.Progression.Chapter02Complete";
    public static bool ChapterThreeUnlocked => PlayerPrefs.GetInt(ChapterTwoKey, 0) == 1;
    public static bool ChapterTwoUnlocked => PlayerPrefs.GetInt(ChapterOneKey, 0) == 1;

    public static void CompleteChapterTwo()
    {
        if (!ChapterTwoUnlocked || ChapterThreeUnlocked) return;
        PlayerPrefs.SetInt(ChapterTwoKey, 1);
        PlayerPrefs.Save();
    }

    public static void CompleteChapterOne()
    {
        if (ChapterTwoUnlocked) return;
        PlayerPrefs.SetInt(ChapterOneKey, 1);
        PlayerPrefs.Save();
    }
}
