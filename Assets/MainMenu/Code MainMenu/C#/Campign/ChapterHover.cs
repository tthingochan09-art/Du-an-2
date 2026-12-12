
using UnityEngine;
using UnityEngine.EventSystems;

public class ChapterHover : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    public CampaignChapterController controller;
    public int chapterIndex;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (controller != null)
            controller.SetHovered(chapterIndex, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (controller != null)
            controller.SetHovered(chapterIndex, false);
    }
}
