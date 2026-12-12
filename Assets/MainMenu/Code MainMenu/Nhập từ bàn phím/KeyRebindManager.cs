
using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class KeyRebindManager : MonoBehaviour
{
    [Serializable]
    public class KeyRow
    {
        public string actionName;
        public Button keyButton;
        public TMP_Text keyText;
    }

    [Header("Input Actions")]
    public InputActionAsset gameControls;

    [Header("Keyboard Rows")]
    public KeyRow[] keyRows = new KeyRow[8];

    [Header("Settings")]
    public string actionMapName = "Player";

    private const string SaveKey = "CustomKeyBindings";

    private InputActionRebindingExtensions.RebindingOperation operation;

    // =========================
    // LOAD SAVED KEY BINDINGS
    // =========================
    void Awake()
    {
        if (gameControls == null)
        {
            Debug.LogError("Chua gan GameControls!");
            return;
        }

        string saved = PlayerPrefs.GetString(SaveKey, "");

        if (!string.IsNullOrEmpty(saved))
        {
            gameControls.LoadBindingOverridesFromJson(saved);
        }
    }

    void Start()
    {
        RefreshAllKeys();
    }

    // =========================
    // GET INPUT ACTION
    // =========================
    InputAction GetAction(int index)
    {
        if (gameControls == null ||
            index < 0 ||
            index >= keyRows.Length ||
            keyRows[index] == null)
        {
            return null;
        }

        string path = actionMapName + "/" +
                      keyRows[index].actionName;

        return gameControls.FindAction(path, false);
    }

    // =========================
    // START REBIND
    // =========================
    public void StartRebind(int index)
    {
        if (operation != null)
            return;

        InputAction action = GetAction(index);

        if (action == null ||
            action.bindings.Count == 0)
        {
            Debug.LogError(
                "Khong tim thay Action hoac Binding!"
            );
            return;
        }

        // Luu duong dan cu
        string oldOverride =
            action.bindings[0].overridePath;

        bool wasEnabled = action.enabled;

        action.Disable();

        if (keyRows[index].keyText != null)
        {
            GameLanguage.SetText(keyRows[index].keyText, "PRESS...");
        }

        operation = action.PerformInteractiveRebinding(0)

            .WithExpectedControlType("Button")

            // Chi nhan phim ban phim
            .WithControlsHavingToMatchPath("<Keyboard>")

            // Khong nhan Any Key
            .WithControlsExcluding("<Keyboard>/anyKey")

            // Chan phim Windows
            .WithControlsExcluding("<Keyboard>/leftMeta")
            .WithControlsExcluding("<Keyboard>/rightMeta")
            .WithControlsExcluding("<Keyboard>/leftWindows")
            .WithControlsExcluding("<Keyboard>/rightWindows")

            // Backspace de huy
            .WithCancelingThrough("<Keyboard>/backspace")

            .OnComplete(op =>
            {
                string newPath =
                    action.bindings[0].effectivePath;

                if (IsDuplicate(index, newPath))
                {
                    // Phim trung: khoi phuc phim cu
                    if (string.IsNullOrEmpty(oldOverride))
                    {
                        action.RemoveBindingOverride(0);
                    }
                    else
                    {
                        action.ApplyBindingOverride(
                            0, oldOverride
                        );
                    }
                }
                else
                {
                    // Luu phim moi, khong hien Console
                    SaveBindings();
                }

                FinishRebind(action, wasEnabled);
            })

            .OnCancel(op =>
            {
                // Huy doi phim, khong hien Console
                FinishRebind(action, wasEnabled);
            });

        operation.Start();
    }

    // =========================
    // CHECK DUPLICATE KEYS
    // =========================
    bool IsDuplicate(int currentIndex, string newPath)
    {
        if (string.IsNullOrEmpty(newPath))
            return false;

        for (int i = 0; i < keyRows.Length; i++)
        {
            if (i == currentIndex)
                continue;

            InputAction otherAction = GetAction(i);

            if (otherAction == null)
                continue;

            for (int j = 0; j < otherAction.bindings.Count; j++)
            {
                string existingPath =
                    otherAction.bindings[j].effectivePath;

                if (string.Equals(
                    existingPath,
                    newPath,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    // =========================
    // FINISH REBIND
    // =========================
    void FinishRebind(
        InputAction action,
        bool wasEnabled)
    {
        operation?.Dispose();
        operation = null;

        if (wasEnabled)
        {
            action.Enable();
        }

        RefreshAllKeys();
    }

    // =========================
    // REFRESH KEY TEXT
    // =========================
    void RefreshAllKeys()
    {
        for (int i = 0; i < keyRows.Length; i++)
        {
            InputAction action = GetAction(i);

            if (action == null ||
                action.bindings.Count == 0 ||
                keyRows[i].keyText == null)
            {
                continue;
            }

            string keyName =
                action.GetBindingDisplayString(0);

            GameLanguage.SetText(keyRows[i].keyText, keyName.ToUpperInvariant());
        }
    }

    // =========================
    // SAVE KEY BINDINGS
    // =========================
    void SaveBindings()
    {
        if (gameControls == null)
            return;

        string json =
            gameControls.SaveBindingOverridesAsJson();

        PlayerPrefs.SetString(SaveKey, json);
        PlayerPrefs.Save();
    }

    // =========================
    // RESET ALL KEYS
    // =========================
    public void ResetAllKeys()
    {
        if (operation != null ||
            gameControls == null)
            return;

        gameControls.RemoveAllBindingOverrides();

        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();

        RefreshAllKeys();
    }

    // =========================
    // CLEANUP
    // =========================
    void OnDestroy()
    {
        if (operation != null)
        {
            operation.Dispose();
            operation = null;
        }
    }
}
