using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

public class UIButtonEffect : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler
{
    [Header("Scale Settings")]
    public float normalScale = 1f;
    public float pressedScale = 0.94f;
    public float animationSpeed = 12f;

    private RectTransform rect;
    private Coroutine scaleCoroutine;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        rect.localScale = Vector3.one * normalScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        ChangeScale(pressedScale);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        ChangeScale(normalScale);
    }

    void OnDisable()
    {
        if (rect != null)
            rect.localScale = Vector3.one * normalScale;
    }

    void ChangeScale(float target)
    {
        if (scaleCoroutine != null)
            StopCoroutine(scaleCoroutine);

        scaleCoroutine = StartCoroutine(ScaleAnimation(target));
    }

    IEnumerator ScaleAnimation(float target)
    {
        Vector3 destination = Vector3.one * target;

        while (Vector3.Distance(rect.localScale, destination) > 0.001f)
        {
            rect.localScale = Vector3.Lerp(
                rect.localScale,
                destination,
                Time.unscaledDeltaTime * animationSpeed
            );

            yield return null;
        }

        rect.localScale = destination;
        scaleCoroutine = null;
    }
}
