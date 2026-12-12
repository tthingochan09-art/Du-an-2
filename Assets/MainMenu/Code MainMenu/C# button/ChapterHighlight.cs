using UnityEngine;
using UnityEngine.UI;

public class ChapterHighlight : MonoBehaviour
{
    public Button[] chapterButtons;
    public Outline[] chapterOutlines;
    public bool[] chapterUnlocked;

    public Color selectedColor = new Color32(214, 193, 138, 255);
    public Color normalColor = new Color32(90, 90, 90, 255);

    private int selectedChapter = -1;

    void Start()
    {
        SelectChapter(0);
    }

    public void SelectChapter(int index)
    {
        if (index < 0 || index >= chapterButtons.Length)
            return;

        if (index >= chapterUnlocked.Length || !chapterUnlocked[index])
        {
            Debug.Log("Chapter is locked!");
            return;
        }

        selectedChapter = index;
        UpdateChapterVisuals();
    }

    void UpdateChapterVisuals()
    {
        for (int i = 0; i < chapterButtons.Length; i++)
        {
            bool unlocked = i < chapterUnlocked.Length
                            && chapterUnlocked[i];

            // Tạm thời cho phép rê chuột vào mọi Chapter
            chapterButtons[i].interactable = true;

            if (chapterOutlines[i] != null)
            {
                chapterOutlines[i].effectColor =
                    i == selectedChapter ? selectedColor : normalColor;
            }
        }
    }

    public int GetSelectedChapter()
    {
        return selectedChapter;
    }
}
