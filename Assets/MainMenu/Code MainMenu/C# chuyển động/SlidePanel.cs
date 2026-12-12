
using UnityEngine;
using System.Collections;

[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public class SlidePanel : MonoBehaviour
{
    [Header("Animation Settings")]
    public float duration = 0.5f;
    public float hiddenDistance = 1920f;

    private RectTransform rect;
    private CanvasGroup canvasGroup;

    private Vector2 visiblePosition;
    private Vector2 hiddenPosition;

    private Coroutine animationCoroutine;
    private bool initialized = false;

    void Awake()
    {
        Initialize();
    }

    void Initialize()
    {
        if (initialized) return;

        rect = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();

        // Vị trí hiển thị ban đầu
        visiblePosition = rect.anchoredPosition;

        // Vị trí ẩn bên phải màn hình
        hiddenPosition = visiblePosition +
                         new Vector2(hiddenDistance, 0);

        initialized = true;
    }

    // Ẩn ngay lập tức khi bắt đầu game
    public void HideImmediate()
    {
        Initialize();

        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
            animationCoroutine = null;
        }

        rect.anchoredPosition = hiddenPosition;
        canvasGroup.alpha = 0;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        gameObject.SetActive(false);
    }

    // Hiện Panel bằng animation
    public void Show()
    {
        Initialize();

        gameObject.SetActive(true);

        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }

        animationCoroutine = StartCoroutine(
            AnimatePanel(
                rect.anchoredPosition,
                visiblePosition,
                canvasGroup.alpha,
                1,
                true
            )
        );
    }

    // Ẩn Panel bằng animation
    public void Hide()
    {
        if (!gameObject.activeSelf) return;

        Initialize();

        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }

        animationCoroutine = StartCoroutine(
            AnimatePanel(
                rect.anchoredPosition,
                hiddenPosition,
                canvasGroup.alpha,
                0,
                false
            )
        );
    }

    IEnumerator AnimatePanel(
        Vector2 startPosition,
        Vector2 endPosition,
        float startAlpha,
        float endAlpha,
        bool showPanel)
    {
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        float time = 0;

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(time / duration);

            // Làm chuyển động mượt
            float smooth = Mathf.SmoothStep(0, 1, t);

            rect.anchoredPosition = Vector2.Lerp(
                startPosition,
                endPosition,
                smooth
            );

            canvasGroup.alpha = Mathf.Lerp(
                startAlpha,
                endAlpha,
                smooth
            );

            yield return null;
        }

        // Đưa về đúng vị trí cuối
        rect.anchoredPosition = endPosition;
        canvasGroup.alpha = endAlpha;

        canvasGroup.interactable = showPanel;
        canvasGroup.blocksRaycasts = showPanel;

        if (!showPanel)
        {
            gameObject.SetActive(false);
        }

        animationCoroutine = null;
    }
}
