
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class SettingsButtonEffect : MonoBehaviour
{
    [Header("Outline cua cac Button")]
    public Outline[] buttonOutlines;

    [Header("Mau phat sang")]
    public Color glowColor = new Color32(214, 193, 138, 255);

    [Header("Cai dat hieu ung")]
    public float glowDuration = 0.25f;
    public float outlineSize = 3f;

    [Header("Button mac dinh")]
    public int defaultButton = 0;

    private int currentSelected = -1;
    private Coroutine glowCoroutine;

    void Start()
    {
        // Tat tat ca Outline
        foreach (Outline outline in buttonOutlines)
        {
            if (outline != null)
                outline.enabled = false;
        }

        SelectButton(defaultButton);
    }

    public void SelectButton(int index)
    {
        if (index < 0 || index >= buttonOutlines.Length)
            return;

        if (glowCoroutine != null)
            StopCoroutine(glowCoroutine);

        // Tat vien cua cac nut khac
        for (int i = 0; i < buttonOutlines.Length; i++)
        {
            if (buttonOutlines[i] != null)
                buttonOutlines[i].enabled = false;
        }

        currentSelected = index;

        Outline selectedOutline = buttonOutlines[index];

        if (selectedOutline != null)
        {
            selectedOutline.enabled = true;

            selectedOutline.effectDistance =
                new Vector2(outlineSize, -outlineSize);

            glowCoroutine = StartCoroutine(
                GlowAnimation(selectedOutline)
            );
        }
    }

    IEnumerator GlowAnimation(Outline outline)
    {
        float time = 0f;

        Color startColor = glowColor;
        startColor.a = 0;

        Color endColor = glowColor;

        while (time < glowDuration)
        {
            time += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(time / glowDuration);

            outline.effectColor =
                Color.Lerp(startColor, endColor, t);

            yield return null;
        }

        outline.effectColor = endColor;
        glowCoroutine = null;
    }
}
