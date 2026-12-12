
using UnityEngine;
using TMPro;

public class InteractionUI : MonoBehaviour
{
    public GameObject interactionPanel;
    public TMP_Text interactionText;
    public TMP_Text interactionKey;

    void Start()
    {
        HideInteraction();
    }

    public void ShowInteraction(string message)
    {
        if (interactionText != null)
            GameLanguage.SetText(interactionText, message);

        if (interactionKey != null)
            GameLanguage.SetText(interactionKey, "[ E ]");

        if (interactionPanel != null)
            interactionPanel.SetActive(true);
    }

    public void HideInteraction()
    {
        if (interactionPanel != null)
            interactionPanel.SetActive(false);
    }

    [ContextMenu("TEST - Show Interaction")]
    public void TestShow()
    {
        ShowInteraction("OPEN ANCIENT DOOR");
    }

    [ContextMenu("TEST - Hide Interaction")]
    public void TestHide()
    {
        HideInteraction();
    }
}