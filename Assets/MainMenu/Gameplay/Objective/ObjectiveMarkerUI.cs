
using UnityEngine;
using TMPro;

public class ObjectiveMarkerUI : MonoBehaviour
{
    [Header("World References")]
    public Camera worldCamera;
    public Transform player;
    public Transform target;

    [Header("UI References")]
    public Canvas canvas;
    public RectTransform markerLayer;
    public RectTransform marker;
    public CanvasGroup markerGroup;
    public TMP_Text markerName;
    public TMP_Text markerDistance;

    [Header("Marker Settings")]
    public string objectiveName = "TOMB ENTRANCE";
    public float screenPadding = 60f;
    public float targetHeightOffset = 0f;
    public float arrivalDistance = 2f;
    public bool hideWhenReached = true;

    private bool markerVisible = true;

    void Start()
    {
        if (worldCamera == null)
            worldCamera = Camera.main;

        if (markerName != null)
            GameLanguage.SetText(markerName, objectiveName);
    }

    void LateUpdate()
    {
        UpdateMarker();
    }

    void UpdateMarker()
    {
        if (worldCamera == null ||
            target == null ||
            markerLayer == null ||
            marker == null)
        {
            SetMarkerVisible(false);
            return;
        }

        Vector3 targetPosition =
            target.position + Vector3.up * targetHeightOffset;

        Vector3 distanceOrigin =
            player != null
                ? player.position
                : worldCamera.transform.position;

        float distance = Vector3.Distance(
            distanceOrigin,
            target.position
        );

        if (markerDistance != null)
        {
            GameLanguage.SetText(markerDistance, Mathf.CeilToInt(distance) + " m");
        }

        if (markerName != null)
            GameLanguage.SetText(markerName, objectiveName);

        if (hideWhenReached &&
            distance <= arrivalDistance)
        {
            SetMarkerVisible(false);
            return;
        }

        SetMarkerVisible(true);

        Vector3 screenPos =
            worldCamera.WorldToScreenPoint(targetPosition);

        // Khi muc tieu nam sau camera,
        // dao huong Marker ve phia mep man hinh.
        if (screenPos.z <= 0f)
        {
            screenPos.x = Screen.width - screenPos.x;
            screenPos.y = Screen.height - screenPos.y;
        }

        // Canvas Screen Space Overlay dung null camera.
        Camera uiCamera = null;

        if (canvas != null &&
            canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            uiCamera = canvas.worldCamera;
        }

        Vector2 localPoint;

        bool converted =
            RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                markerLayer,
                new Vector2(screenPos.x, screenPos.y),
                uiCamera,
                out localPoint
            );

        if (!converted)
        {
            SetMarkerVisible(false);
            return;
        }

        // Giu Marker khong bi cat o mep man hinh.
        float halfW = markerLayer.rect.width * 0.5f;
        float halfH = markerLayer.rect.height * 0.5f;

        float markerHalfW = marker.rect.width * 0.5f;
        float markerHalfH = marker.rect.height * 0.5f;

        float minX = -halfW + markerHalfW + screenPadding;
        float maxX = halfW - markerHalfW - screenPadding;

        float minY = -halfH + markerHalfH + screenPadding;
        float maxY = halfH - markerHalfH - screenPadding;

        // Tranh loi neu man hinh qua nho.
        if (minX > maxX)
            minX = maxX = 0f;

        if (minY > maxY)
            minY = maxY = 0f;

        localPoint.x = Mathf.Clamp(
            localPoint.x, minX, maxX
        );

        localPoint.y = Mathf.Clamp(
            localPoint.y, minY, maxY
        );

        marker.anchoredPosition = localPoint;
    }

    void SetMarkerVisible(bool visible)
    {
        markerVisible = visible;

        if (markerGroup != null)
        {
            markerGroup.alpha = visible ? 1f : 0f;
            markerGroup.interactable = false;
            markerGroup.blocksRaycasts = false;
        }
        else if (marker != null)
        {
            // Chi bat/tat con, khong tat Script Manager.
            if (marker.gameObject.activeSelf != visible)
                marker.gameObject.SetActive(visible);
        }
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    public void SetObjectiveName(string newName)
    {
        objectiveName = newName;

        if (markerName != null)
            GameLanguage.SetText(markerName, newName);
    }

    public void ShowMarker()
    {
        hideWhenReached = false;
        SetMarkerVisible(true);
    }

    public void HideMarker()
    {
        target = null;
        SetMarkerVisible(false);
    }

    [ContextMenu("TEST - Tomb Entrance")]
    public void TestTombEntrance()
    {
        SetObjectiveName("TOMB ENTRANCE");
    }

    [ContextMenu("TEST - Ancient Chamber")]
    public void TestAncientChamber()
    {
        SetObjectiveName("ANCIENT CHAMBER");
    }
}
