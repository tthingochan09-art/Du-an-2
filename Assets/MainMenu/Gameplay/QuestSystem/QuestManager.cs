
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

[System.Serializable]
public class QuestData
{
    public string questID = "quest_01";
    public string questName = "Tim kiem manh moi";

    [TextArea(2, 4)]
    public string description = "Tim kiem 3 manh moi";
}

public class QuestManager : MonoBehaviour
{
    [Header("QUEST DATA")]
    [SerializeField]
    private List<QuestData> quests =
        new List<QuestData>();

    [Header("QUEST NOTIFICATION")]
    [SerializeField] private RectTransform questNotification;
    [SerializeField] private TMP_Text questTitle;
    [SerializeField] private string trackerLabel = "NHIỆM VỤ MỚI";
    [SerializeField] private TMP_Text questDescription;

    [Header("QUEST RESULT")]
    [SerializeField] private GameObject questResultPanel;
    [SerializeField] private TMP_Text resultTitle;
    [SerializeField] private string completionLabel = "MISSION COMPLETED";

    [Header("NOTIFICATION ANIMATION")]
    [SerializeField] private float hiddenX = -700f;
    [SerializeField] private float visibleX = 36f;
    [SerializeField] private float slideDuration = 0.6f;

    [Header("RESULT ANIMATION")]
    [SerializeField] private float fadeDuration = 0.5f;
    [SerializeField] private float resultHoldTime = 3f;

    [Header("AUTO QUEST")]
    [SerializeField] private bool autoStartQuest = true;
    [SerializeField] private float autoStartDelay = 1f;
    [SerializeField] private bool autoNextQuest = true;

    [Header("RESTART QUEST")]
    [SerializeField] private UnityEvent onQuestRetry;

    [Header("TEST MODE")]
    [SerializeField] private bool enableTestKeys = true;

    private QuestData currentQuest;

    private readonly HashSet<string> completedQuests =
        new HashSet<string>();

    private CanvasGroup resultCanvasGroup;
    private Coroutine notificationRoutine;
    private Coroutine resultRoutine;

    private bool isShowingResult;

    public string CurrentQuestID =>
        currentQuest != null ? currentQuest.questID : "";

    public bool HasActiveQuest => currentQuest != null;

    // =============================
    // KHOI TAO
    // =============================

    private void Awake()
    {
        if (questNotification != null)
        {
            Vector2 pos = questNotification.anchoredPosition;
            pos.x = hiddenX;
            questNotification.anchoredPosition = pos;
        }

        if (questResultPanel != null)
        {
            resultCanvasGroup =
                questResultPanel.GetComponent<CanvasGroup>();

            if (resultCanvasGroup == null)
            {
                resultCanvasGroup =
                    questResultPanel.AddComponent<CanvasGroup>();
            }

            resultCanvasGroup.alpha = 0f;
            resultCanvasGroup.interactable = false;
            resultCanvasGroup.blocksRaycasts = false;

            questResultPanel.SetActive(false);
        }
    }

    // =============================
    // TU DONG NHAN NHIEM VU
    // =============================

    private IEnumerator Start()
    {
        if (!autoStartQuest)
            yield break;

        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, autoStartDelay)
        );

        StartNextAvailableQuest();
    }

    // =============================
    // PHIM TEST
    // =============================

    private void Update()
    {
        if (!enableTestKeys || isShowingResult)
            return;

        // J: Nhan nhiem vu neu chua co
        if (Input.GetKeyDown(KeyCode.J))
        {
            StartNextAvailableQuest();
        }

        // K: Hoan thanh nhiem vu
        if (Input.GetKeyDown(KeyCode.K))
        {
            CompleteCurrentQuest();
        }

        // L: That bai nhiem vu
        if (Input.GetKeyDown(KeyCode.L))
        {
            FailCurrentQuest();
        }
    }

    // =============================
    // TIM NHIEM VU TIEP THEO
    // =============================

    public void StartNextAvailableQuest()
    {
        if (currentQuest != null || isShowingResult)
            return;

        foreach (QuestData quest in quests)
        {
            if (quest == null ||
                string.IsNullOrEmpty(quest.questID))
                continue;

            if (!completedQuests.Contains(quest.questID))
            {
                StartQuest(quest.questID);
                return;
            }
        }

        Debug.Log("DA HOAN THANH TAT CA NHIEM VU!");
    }

    // =============================
    // BAT DAU NHIEM VU
    // =============================

    public void StartQuest(string questID)
    {
        if (currentQuest != null || isShowingResult)
            return;

        if (completedQuests.Contains(questID))
            return;

        QuestData selectedQuest = quests.Find(
            q => q != null && q.questID == questID
        );

        if (selectedQuest == null)
        {
            Debug.LogWarning(
                "Khong tim thay nhiem vu: " + questID
            );
            return;
        }

        currentQuest = selectedQuest;

        Debug.Log("Bat dau nhiem vu: " +
                  currentQuest.questID);

        ShowNotification();
    }

    // =============================
    // HIEN THONG BAO NHIEM VU
    // =============================

    private void ShowNotification()
    {
        if (currentQuest == null)
            return;

        if (questTitle != null)
        {
            GameLanguage.SetText(questTitle, trackerLabel);
        }

        if (questDescription != null)
        {
            GameLanguage.SetText(questDescription, currentQuest.questName + "\n" +
                currentQuest.description);
        }

        if (questNotification == null)
            return;

        questNotification.gameObject.SetActive(true);

        if (notificationRoutine != null)
        {
            StopCoroutine(notificationRoutine);
            notificationRoutine = null;
        }

        notificationRoutine =
            StartCoroutine(SlideNotification());
    }

    // =============================
    // ANIMATION TRUOT TU TRAI
    // =============================

    private IEnumerator SlideNotification()
    {
        Vector2 pos = questNotification.anchoredPosition;

        pos.x = hiddenX;
        questNotification.anchoredPosition = pos;

        float time = 0f;
        float duration = Mathf.Max(0.01f, slideDuration);

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(time / duration);

            // SmoothStep cho chuyen dong muot
            t = t * t * (3f - 2f * t);

            pos.x = Mathf.Lerp(hiddenX, visibleX, t);

            questNotification.anchoredPosition = pos;

            yield return null;
        }

        pos.x = visibleX;
        questNotification.anchoredPosition = pos;

        notificationRoutine = null;
    }

    // =============================
    // AN THONG BAO NHIEM VU
    // =============================

    private void HideNotification()
    {
        if (notificationRoutine != null)
        {
            StopCoroutine(notificationRoutine);
            notificationRoutine = null;
        }

        if (questNotification == null)
            return;

        Vector2 pos = questNotification.anchoredPosition;
        pos.x = hiddenX;

        questNotification.anchoredPosition = pos;
    }

    // =============================
    // HOAN THANH NHIEM VU
    // =============================

    public void CompleteCurrentQuest()
    {
        if (currentQuest == null || isShowingResult)
            return;

        string finishedID = currentQuest.questID;

        completedQuests.Add(finishedID);

        Debug.Log("MISSION COMPLETED: " + finishedID);

        currentQuest = null;

        HideNotification();

        BeginResult(true);
    }

    // =============================
    // THAT BAI NHIEM VU
    // =============================

    public void FailCurrentQuest()
    {
        if (currentQuest == null || isShowingResult)
            return;

        Debug.Log(
            "MISSION FAILED: " + currentQuest.questID
        );

        HideNotification();

        BeginResult(false);
    }

    // =============================
    // BAT DAU HIEU UNG KET QUA
    // =============================

    private void BeginResult(bool success)
    {
        if (resultRoutine != null)
        {
            StopCoroutine(resultRoutine);
            resultRoutine = null;
        }

        isShowingResult = true;

        if (resultTitle != null)
        {
            GameLanguage.SetText(resultTitle, success
                ? completionLabel
                : "MISSION FAILED");

            resultTitle.color = Color.white;
        }

        if (questResultPanel == null ||
            resultCanvasGroup == null)
        {
            FinishResult(success);
            return;
        }

        questResultPanel.SetActive(true);

        resultRoutine =
            StartCoroutine(ShowResultAnimation(success));
    }

    // =============================
    // FADE IN - GIU - FADE OUT
    // =============================

    private IEnumerator ShowResultAnimation(bool success)
    {
        resultCanvasGroup.alpha = 0f;
        resultCanvasGroup.interactable = false;
        resultCanvasGroup.blocksRaycasts = false;

        float duration = Mathf.Max(0.01f, fadeDuration);

        // FADE IN
        float time = 0f;

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;

            resultCanvasGroup.alpha =
                Mathf.Clamp01(time / duration);

            yield return null;
        }

        resultCanvasGroup.alpha = 1f;

        // GIU THONG BAO
        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, resultHoldTime)
        );

        // FADE OUT
        time = 0f;

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;

            resultCanvasGroup.alpha =
                1f - Mathf.Clamp01(time / duration);

            yield return null;
        }

        resultCanvasGroup.alpha = 0f;

        questResultPanel.SetActive(false);

        resultRoutine = null;

        FinishResult(success);
    }

    // =============================
    // XU LY SAU KHI HET HIEU UNG
    // =============================

    private void FinishResult(bool success)
    {
        isShowingResult = false;

        if (success)
        {
            // Tu chuyen sang nhiem vu tiep theo
            if (autoNextQuest)
            {
                StartNextAvailableQuest();
            }
        }
        else if (currentQuest != null)
        {
            // Goi su kien reset gameplay
            onQuestRetry?.Invoke();

            // Hien lai nhiem vu vua that bai
            ShowNotification();
        }
    }

    // =============================
    // KIEM TRA NHIEM VU
    // =============================

    public bool IsQuestCompleted(string questID)
    {
        return completedQuests.Contains(questID);
    }

    public void RestartDemoQuest(string questID)
    {
        if (resultRoutine != null)
            StopCoroutine(resultRoutine);
        resultRoutine = null;
        isShowingResult = false;
        if (questResultPanel != null)
            questResultPanel.SetActive(false);
        HideNotification();
        currentQuest = null;
        completedQuests.Remove(questID);
        StartQuest(questID);
    }
}
