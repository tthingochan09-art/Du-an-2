
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class CheckpointManager : MonoBehaviour
{
    [Header("Checkpoint UI")]
    public GameObject checkpointPanel;
    public CanvasGroup checkpointCanvasGroup;
    public TMP_Text checkpointTitle;
    public TMP_Text checkpointSubtitle;

    [Header("Respawn")]
    public Transform player;
    public Transform checkpointTarget;
    public GameplayUIManager gameplayUI;

    [Header("Fade Animation")]
    [Min(0.01f)] public float fadeInDuration = 0.4f;
    [Min(0f)] public float showDuration = 2f;
    [Min(0.01f)] public float fadeOutDuration = 0.6f;

    private Coroutine notificationRoutine;
    private Vector3 initialPosition;
    private Quaternion initialRotation;

    private Vector3 savedPosition;
    private Quaternion savedRotation;
    private bool hasCheckpoint;

    private string SavePrefix
    {
        get
        {
            return "Checkpoint_" +
                SceneManager.GetActiveScene().name + "_";
        }
    }

    void Awake()
    {
        // Vi tri ban dau dung khi chua co Checkpoint
        if (player != null)
        {
            initialPosition = player.position;
            initialRotation = player.rotation;
        }

        LoadCheckpoint();

        if (checkpointPanel != null)
            checkpointPanel.SetActive(false);

        if (checkpointCanvasGroup != null)
        {
            checkpointCanvasGroup.alpha = 0f;
            checkpointCanvasGroup.interactable = false;
            checkpointCanvasGroup.blocksRaycasts = false;
        }
    }

    // =====================================
    // ACTIVATE CHECKPOINT
    // =====================================

    public void ActivateCheckpoint()
    {
        if (checkpointTarget == null)
        {
            Debug.LogError(
                "CheckpointManager: Chua gan Checkpoint Target!"
            );
            return;
        }

        savedPosition = checkpointTarget.position;
        savedRotation = checkpointTarget.rotation;
        hasCheckpoint = true;

        SaveCheckpoint();

        ShowNotification(
            "CHECKPOINT REACHED",
            "PROGRESS SAVED"
        );
    }

    // =====================================
    // SAVE CHECKPOINT
    // =====================================

    void SaveCheckpoint()
    {
        PlayerPrefs.SetInt(SavePrefix + "Active", 1);

        PlayerPrefs.SetFloat(
            SavePrefix + "PosX", savedPosition.x);
        PlayerPrefs.SetFloat(
            SavePrefix + "PosY", savedPosition.y);
        PlayerPrefs.SetFloat(
            SavePrefix + "PosZ", savedPosition.z);

        PlayerPrefs.SetFloat(
            SavePrefix + "RotX", savedRotation.x);
        PlayerPrefs.SetFloat(
            SavePrefix + "RotY", savedRotation.y);
        PlayerPrefs.SetFloat(
            SavePrefix + "RotZ", savedRotation.z);
        PlayerPrefs.SetFloat(
            SavePrefix + "RotW", savedRotation.w);

        PlayerPrefs.Save();
    }

    // =====================================
    // LOAD CHECKPOINT
    // =====================================

    void LoadCheckpoint()
    {
        hasCheckpoint =
            PlayerPrefs.GetInt(
                SavePrefix + "Active", 0) == 1;

        if (!hasCheckpoint)
            return;

        savedPosition = new Vector3(
            PlayerPrefs.GetFloat(SavePrefix + "PosX"),
            PlayerPrefs.GetFloat(SavePrefix + "PosY"),
            PlayerPrefs.GetFloat(SavePrefix + "PosZ")
        );

        savedRotation = new Quaternion(
            PlayerPrefs.GetFloat(SavePrefix + "RotX"),
            PlayerPrefs.GetFloat(SavePrefix + "RotY"),
            PlayerPrefs.GetFloat(SavePrefix + "RotZ"),
            PlayerPrefs.GetFloat(SavePrefix + "RotW", 1f)
        );
    }

    // =====================================
    // SHOW CHECKPOINT NOTIFICATION
    // =====================================

    public void ShowNotification(
        string title,
        string subtitle)
    {
        if (checkpointPanel == null ||
            checkpointCanvasGroup == null)
            return;

        if (notificationRoutine != null)
            StopCoroutine(notificationRoutine);

        if (checkpointTitle != null)
            GameLanguage.SetText(checkpointTitle, title);

        if (checkpointSubtitle != null)
            GameLanguage.SetText(checkpointSubtitle, subtitle);

        checkpointPanel.SetActive(true);

        notificationRoutine =
            StartCoroutine(NotificationAnimation());
    }

    IEnumerator NotificationAnimation()
    {
        checkpointCanvasGroup.alpha = 0f;

        // Fade In
        float elapsed = 0f;

        while (elapsed < fadeInDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / fadeInDuration);

            checkpointCanvasGroup.alpha =
                Mathf.SmoothStep(0f, 1f, t);

            yield return null;
        }

        checkpointCanvasGroup.alpha = 1f;

        // Hien thong bao
        yield return new WaitForSecondsRealtime(
            showDuration);

        // Fade Out
        elapsed = 0f;

        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / fadeOutDuration);

            checkpointCanvasGroup.alpha =
                1f - Mathf.SmoothStep(0f, 1f, t);

            yield return null;
        }

        checkpointCanvasGroup.alpha = 0f;
        checkpointPanel.SetActive(false);
        notificationRoutine = null;
    }

    // =====================================
    // RESPAWN AT CHECKPOINT
    // =====================================

    public void RespawnAtCheckpoint()
    {
        if (player != null)
        {
            Vector3 position = hasCheckpoint
                ? savedPosition
                : initialPosition;

            Quaternion rotation = hasCheckpoint
                ? savedRotation
                : initialRotation;

            // Ho tro truong hop Player co
            // CharacterController.
            CharacterController controller =
                player.GetComponent<CharacterController>();

            if (controller != null)
                controller.enabled = false;

            player.SetPositionAndRotation(
                position, rotation);

            if (controller != null)
                controller.enabled = true;
        }

        // Dong Death UI va tiep tuc thoi gian
        if (gameplayUI != null)
            gameplayUI.RetryGame();
        else
            Time.timeScale = 1f;
    }

    // =====================================
    // RESET SAVED CHECKPOINT
    // =====================================

    public void ClearCheckpoint()
    {
        hasCheckpoint = false;

        string[] keys =
        {
            "Active",
            "PosX", "PosY", "PosZ",
            "RotX", "RotY", "RotZ", "RotW"
        };

        foreach (string key in keys)
            PlayerPrefs.DeleteKey(SavePrefix + key);

        PlayerPrefs.Save();
    }

    // =====================================
    // TEST IN INSPECTOR
    // =====================================

    [ContextMenu("TEST - Activate Checkpoint")]
    public void TestActivate()
    {
        ActivateCheckpoint();
    }

    [ContextMenu("TEST - Respawn")]
    public void TestRespawn()
    {
        RespawnAtCheckpoint();
    }

    [ContextMenu("TEST - Clear Checkpoint")]
    public void TestClear()
    {
        ClearCheckpoint();
    }
}
