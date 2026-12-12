using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class GameplayUIDemo : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Transform objective;
    [SerializeField] private Transform checkpoint;
    [SerializeField] private RectTransform[] playerMarkers;
    [SerializeField] private RectTransform[] objectiveMarkers;
    [SerializeField] private RectTransform[] checkpointMarkers;
    [SerializeField] private RectTransform[] origins;
    [SerializeField, Min(1f)] private float mapHalfExtent = 32f;
    [SerializeField] private Slider energyBar;
    [SerializeField] private TMP_Text energyValue;
    [SerializeField] private QuestManager quest;
    [SerializeField] private TMP_Text checklist;
    [SerializeField] private GameObject toast;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private InteractionUI interaction;
    [SerializeField] private GameObject expandedMap;
    [SerializeField] private GameObject inventory;
    [SerializeField] private ForestPasswordPuzzleController forestPuzzle;
    [SerializeField] private ForestMissionFlow forestMission;
    [SerializeField] private Transform routeEnd;
    [SerializeField] private RectTransform[] endMarkers;
    [SerializeField] private RectTransform[] objectiveAreas;

    private Vector3 mapCenter;
    private float energy = 100f;
    private string questId;
    private bool relayScanned;
    private float toastUntil;
    private int shownEnergy = -1;

    private void Start()
    {
        if (player != null)
            mapCenter = player.position + Vector3.forward * 10f;
    }

    private void Update()
    {
        if (forestPuzzle == null)
            UpdateQuest();

        var keys = Keyboard.current;
        if (keys == null || Time.timeScale <= 0f || (forestPuzzle != null && forestPuzzle.IsOpen) ||
            (expandedMap != null && expandedMap.activeInHierarchy) ||
            (inventory != null && inventory.activeInHierarchy))
            return;

        var movement = new Vector3(
            (keys.dKey.isPressed ? 1f : 0f) - (keys.aKey.isPressed ? 1f : 0f),
            0f,
            (keys.wKey.isPressed ? 1f : 0f) - (keys.sKey.isPressed ? 1f : 0f));

        bool sprinting = keys.leftShiftKey.isPressed && movement.sqrMagnitude > 0f && energy > 1f;
        energy = Mathf.Clamp(energy + (sprinting ? -34f : 18f) * Time.deltaTime, 0f, 100f);
        if (forestPuzzle == null && player != null && movement.sqrMagnitude > 0f)
        {
            Vector3 direction = movement.normalized;
            player.position += direction * (sprinting ? 10f : 5f) * Time.deltaTime;
            player.rotation = Quaternion.LookRotation(direction);
        }

        if (forestPuzzle == null && keys.eKey.wasPressedThisFrame)
        {
            if (relayScanned)
                CompleteMission();
            else
                ScanRelay();
        }
    }

    private void LateUpdate()
    {
        UpdateMarkers(playerMarkers, player, true);
        Transform currentObjective = forestMission == null ? objective : forestMission.MapTarget;
        var profile = forestMission == null ? null : forestMission.Profile;
        if (profile != null && !profile.showExactObjectiveMarkers)
            currentObjective = null;
        if (objectiveMarkers != null && forestMission != null)
            foreach (var marker in objectiveMarkers)
                if (marker != null) marker.gameObject.SetActive(currentObjective != null);
        UpdateMarkers(objectiveMarkers, currentObjective, false);
        if (objectiveAreas != null && forestMission != null)
        {
            bool show = forestMission.TryGetMapArea(out Vector3 area);
            foreach (var marker in objectiveAreas)
                if (marker != null) marker.gameObject.SetActive(show);
            if (show) UpdateMarkerPositions(objectiveAreas, area, 0f, false);
        }
        UpdateMarkers(checkpointMarkers, checkpoint, false);
        if (endMarkers != null)
            foreach (var marker in endMarkers)
                if (marker != null) marker.gameObject.SetActive(forestMission == null || forestMission.CaveDiscovered);
        UpdateMarkers(endMarkers, routeEnd, false);

        int value = Mathf.RoundToInt(energy);
        if (energyBar != null)
            energyBar.SetValueWithoutNotify(energy);
        if (energyValue != null && shownEnergy != value)
            GameLanguage.SetText(energyValue, value + "%");
        shownEnergy = value;
    }

    private void UpdateMarkers(RectTransform[] markers, Transform target, bool rotate)
    {
        if (markers == null || target == null || origins == null)
            return;
        UpdateMarkerPositions(markers, target.position, target.eulerAngles.y, rotate);
    }

    private void UpdateMarkerPositions(RectTransform[] markers, Vector3 position, float heading, bool rotate)
    {
        Vector3 offset = position - mapCenter;
        var normalized = Vector2.ClampMagnitude(new Vector2(offset.x, offset.z) / mapHalfExtent, 1f);
        for (int i = 0; i < markers.Length && i < origins.Length; i++)
        {
            RectTransform marker = markers[i];
            RectTransform origin = origins[i];
            if (marker == null || origin == null)
                continue;

            marker.anchoredPosition = new Vector2(normalized.x * (origin.rect.width * .5f - 14f),
                normalized.y * (origin.rect.height * .5f - 14f));
            if (rotate)
                marker.localRotation = Quaternion.Euler(0f, 0f, -heading);
        }
    }

    private void UpdateQuest()
    {
        string id = quest != null ? quest.CurrentQuestID : "";
        if (id != questId)
        {
            questId = id;
            relayScanned = false;
            bool active = !string.IsNullOrEmpty(id);
            toastUntil = active ? Time.unscaledTime + 2.5f : 0f;
            if (interaction != null)
            {
                if (active)
                    interaction.ShowInteraction("Scan relay (demo)");
                else
                    interaction.HideInteraction();
            }
            RefreshChecklist();
        }

        bool showingResult = resultPanel != null && resultPanel.activeSelf;
        if (toast != null)
            toast.SetActive(!showingResult && Time.unscaledTime < toastUntil);
        if (showingResult && relayScanned)
        {
            relayScanned = false;
            if (interaction != null && !string.IsNullOrEmpty(id))
                interaction.ShowInteraction("Scan relay (demo)");
            RefreshChecklist();
        }
    }

    private void RefreshChecklist()
    {
        if (checklist != null)
            GameLanguage.SetText(checklist, relayScanned
                ? "<color=#7BE0C3>[x]</color> Scan the relay\n<color=#8BA5B1>[ ]</color> Confirm extraction"
                : "<color=#8BA5B1>[ ]</color> Scan the relay\n<color=#8BA5B1>[ ]</color> Confirm extraction");
    }

    [ContextMenu("Demo / Scan relay")]
    private void ScanRelay()
    {
        if (!Application.isPlaying || quest == null || !quest.HasActiveQuest ||
            (resultPanel != null && resultPanel.activeSelf))
            return;

        relayScanned = true;
        RefreshChecklist();
        if (interaction != null)
            interaction.ShowInteraction("Confirm extraction (demo)");
    }

    [ContextMenu("Demo / Complete mission")]
    private void CompleteMission()
    {
        if (Application.isPlaying && quest != null && forestMission == null)
            quest.CompleteCurrentQuest();
    }

    [ContextMenu("Demo / Fail mission")]
    private void FailMission()
    {
        if (Application.isPlaying && quest != null && forestMission == null)
            quest.FailCurrentQuest();
    }
}
