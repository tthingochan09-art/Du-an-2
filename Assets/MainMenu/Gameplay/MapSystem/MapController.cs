
using UnityEngine;
using UnityEngine.UI;

public class MapController : MonoBehaviour
{
    [Header("MAP UI")]
    [SerializeField] private GameObject mapPanel;
    [SerializeField] private Button miniMapButton;
    [SerializeField] private Button mapCloseButton;

    [Header("SETTINGS")]
    [SerializeField] private bool pauseGameWhenOpen = false;

    private bool isMapOpen;
    private float previousTimeScale = 1f;

    public bool IsMapOpen => isMapOpen;

    private void Awake()
    {
        if (mapPanel != null)
            mapPanel.SetActive(false);

        if (miniMapButton != null)
            miniMapButton.onClick.AddListener(OpenMap);

        if (mapCloseButton != null)
            mapCloseButton.onClick.AddListener(CloseMap);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
            ToggleMap();
    }

    private void LateUpdate()
    {
        if (isMapOpen && Input.GetKeyDown(KeyCode.Escape))
            CloseMap();
    }

    public void ToggleMap()
    {
        if (isMapOpen)
            CloseMap();
        else
            OpenMap();
    }

    public void OpenMap()
    {
        if (isMapOpen || mapPanel == null)
            return;

        isMapOpen = true;
        mapPanel.SetActive(true);

        if (pauseGameWhenOpen)
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }
    }

    public void CloseMap()
    {
        if (!isMapOpen)
            return;

        isMapOpen = false;
        mapPanel.SetActive(false);

        if (pauseGameWhenOpen)
            Time.timeScale = previousTimeScale;
    }

    private void OnDestroy()
    {
        if (miniMapButton != null)
            miniMapButton.onClick.RemoveListener(OpenMap);

        if (mapCloseButton != null)
            mapCloseButton.onClick.RemoveListener(CloseMap);

        if (isMapOpen && pauseGameWhenOpen)
            Time.timeScale = previousTimeScale;
    }
}
