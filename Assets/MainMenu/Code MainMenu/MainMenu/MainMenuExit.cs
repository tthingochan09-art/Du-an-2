using UnityEngine;
#if !UNITY_EDITOR
using System.Collections;
#endif

public class MainMenuExit : MonoBehaviour
{
    [Header("Main Menu")]
    public GameObject mainMenuPanel;
    public CanvasGroup mainMenuCanvasGroup;

    [Header("Fade Settings")]
    [Range(0.1f, 3f)]
    public float fadeDuration = 0.5f;

#if !UNITY_EDITOR
    private bool isExiting;
#endif

    public void ExitGame()
    {
#if UNITY_EDITOR
        QuitGame();
#else
        if (isExiting)
            return;

        if (mainMenuPanel == null ||
            mainMenuCanvasGroup == null)
        {
            QuitGame();
            return;
        }

        StartCoroutine(FadeOutRoutine());
#endif
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

#if !UNITY_EDITOR
    private IEnumerator FadeOutRoutine()
    {
        isExiting = true;

        mainMenuCanvasGroup.interactable = false;
        mainMenuCanvasGroup.blocksRaycasts = false;

        float startAlpha = mainMenuCanvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / fadeDuration
            );

            t = Mathf.SmoothStep(0f, 1f, t);

            mainMenuCanvasGroup.alpha =
                Mathf.Lerp(startAlpha, 0f, t);

            yield return null;
        }

        mainMenuCanvasGroup.alpha = 0f;
        mainMenuPanel.SetActive(false);

        QuitGame();

        isExiting = false;
    }
#endif
}
