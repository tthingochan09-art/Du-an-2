
using UnityEngine;

public class SettingsTabController : MonoBehaviour
{
    [Header("Settings Content")]
    public GameObject[] contentPanels;

    [Header("Default Tab")]
    public int defaultTab = 0;

    void Start()
    {
        ShowTab(defaultTab);
    }

    public void ShowTab(int index)
    {
        if (index < 0 || index >= contentPanels.Length)
            return;

        for (int i = 0; i < contentPanels.Length; i++)
        {
            contentPanels[i].SetActive(i == index);
        }
    }
}
