
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

[RequireComponent(typeof(Button))]
public class ResetButtonEffect : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [Header("Outline")]
    public Outline outline;

    [Header("Scale Settings")]
    public float normalScale = 1f;
    public float hoverScale = 1.04f;
    public float pressedScale = 0.95f;
    public float animationSpeed = 12f;

    private RectTransform rect;
    private Button button;
    private Coroutine scaleCoroutine;

    private bool isHovering;
    private bool isPressed;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        button = GetComponent<Button>();

        if (outline == null)
            outline = GetComponent<Outline>();

        if (outline != null)
            outline.enabled = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!button.interactable) return;

        isHovering = true;

        if (outline != null)
            outline.enabled = true;

        AnimateScale(hoverScale);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
        isPressed = false;

        if (outline != null)
            outline.enabled = false;

        AnimateScale(normalScale);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!button.interactable) return;

        isPressed = true;
        AnimateScale(pressedScale);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;

        AnimateScale(
            isHovering ? hoverScale : normalScale
        );
    }

    void AnimateScale(float targetScale)
    {
        if (scaleCoroutine != null)
            StopCoroutine(scaleCoroutine);

        scaleCoroutine = StartCoroutine(
            ScaleRoutine(targetScale)
        );
    }

    IEnumerator ScaleRoutine(float target)
    {
        Vector3 start = rect.localScale;
        Vector3 end = Vector3.one * target;

        float duration = 0.12f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            t = Mathf.SmoothStep(0f, 1f, t);

            rect.localScale = Vector3.Lerp(
                start, end, t
            );

            yield return null;
        }

        rect.localScale = end;
        scaleCoroutine = null;
    }

    void OnDisable()
    {
        if (outline != null)
            outline.enabled = false;

        if (rect != null)
            rect.localScale = Vector3.one * normalScale;

        isHovering = false;
        isPressed = false;
    }
}