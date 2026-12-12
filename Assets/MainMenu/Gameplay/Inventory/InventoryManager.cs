
using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class InventoryManager : MonoBehaviour
{
    [Serializable]
    public class InventorySlot
    {
        public Button button;
        public Image icon;
        public TMP_Text quantityText;
        public Outline outline;
    }

    [Header("Inventory Panel")]
    public GameObject inventoryPanel;
    [SerializeField] private ForestPasswordPuzzleController forestPuzzle;

    [Header("12 Inventory Slots")]
    public InventorySlot[] slots = new InventorySlot[12];

    [Header("Item Details")]
    public Image detailsIcon;
    public TMP_Text detailsName;
    public TMP_Text detailsDescription;
    public TMP_Text detailsQuantity;

    private const int FuseSlot = 0;
    private TMP_Text fuseLabel;
    private Sprite fuseSprite;

    private bool inventoryOpen = false;
    private int selectedSlot = -1;
    private Button backpackButton;
    private bool CanOpen => Time.timeScale > 0f && (forestPuzzle == null || forestPuzzle.CanOpenInventory);

    private float previousTimeScale = 1f;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;

    private void Awake()
    {
        if (inventoryPanel != null)
            inventoryPanel.SetActive(false);
    }

    void Start()
    {
        // Dang ky su kien cho 12 slot
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;

            if (slots[i] != null &&
                slots[i].button != null)
            {
                slots[i].button.onClick.AddListener(
                    () => SelectSlot(index)
                );
            }
        }

        if (inventoryPanel != null && forestPuzzle != null)
        {
            PopupPresentation.Widen(inventoryPanel.transform.Find("InventoryContent"));
            CreateBackpackButton();
            var texture = Resources.Load<Texture2D>("SpareFuseIcon");
            if (texture != null)
                fuseSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f);
            // The legacy scene reference points to the details background.
            var displayedIcon = detailsName != null ? detailsName.transform.parent.Find("ItemDetailsIcon") : null;
            if (displayedIcon != null)
                detailsIcon = displayedIcon.GetComponent<Image>();
            if (slots.Length > FuseSlot && slots[FuseSlot]?.button != null)
            {
                var button = (RectTransform)slots[FuseSlot].button.transform;
                var icon = slots[FuseSlot].icon;
                if (icon != null)
                {
                    icon.rectTransform.anchoredPosition = new Vector2(0, 26);
                    icon.rectTransform.sizeDelta = new Vector2(84, 68);
                }
                fuseLabel = IronDepthInterface.Label(button, "SPARE FUSE", 0, 0, 0, 0, 15,
                    PopupPresentation.Ash, TextAlignmentOptions.Center);
                fuseLabel.rectTransform.anchorMin = Vector2.zero;
                fuseLabel.rectTransform.anchorMax = Vector2.right;
                fuseLabel.rectTransform.offsetMin = new Vector2(6, 18);
                fuseLabel.rectTransform.offsetMax = new Vector2(-6, 58);
                fuseLabel.textWrappingMode = TextWrappingModes.Normal;
                fuseLabel.overflowMode = TextOverflowModes.Truncate;
                fuseLabel.name = "SpareFuseLabel";
                fuseLabel.fontStyle = FontStyles.Bold;
            }
        }

        RefreshInventory();
    }

    private void CreateBackpackButton()
    {
        backpackButton = IronDepthInterface.Button(inventoryPanel.transform.parent, "BACKPACK", 0, 0, 164, 44, OpenInventory);
        backpackButton.name = "BackpackButton";
        backpackButton.transform.SetSiblingIndex(inventoryPanel.transform.GetSiblingIndex());
        var rect = (RectTransform)backpackButton.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 0);
        rect.anchoredPosition = new Vector2(0, 28);
        PopupPresentation.BoundLabels(rect);
        var label = backpackButton.GetComponentInChildren<TMP_Text>();
        label.margin = new Vector4(31, 1, 6, 1);

        var iconColor = PopupPresentation.Ash;
        var anchor = Vector2.up;
        IronDepthInterface.Frame(rect, "Backpack handle", anchor, anchor, new Vector2(22, -9), new Vector2(9, 5), iconColor);
        IronDepthInterface.Frame(rect, "Backpack body", anchor, anchor, new Vector2(16, -14), new Vector2(21, 20), iconColor);
        IronDepthInterface.Frame(rect, "Backpack pocket", anchor, anchor, new Vector2(20, -24), new Vector2(13, 6),
            new Color32(38, 60, 67, 255));
        backpackButton.gameObject.SetActive(CanOpen);
    }

    void Update()
    {
        if (backpackButton != null)
        {
            bool show = CanOpen && !inventoryOpen;
            if (backpackButton.gameObject.activeSelf != show)
                backpackButton.gameObject.SetActive(show);
        }

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.iKey.wasPressedThisFrame)
        {
            ToggleInventory();
        }
    }

    public void ToggleInventory()
    {
        if (inventoryOpen)
        {
            CloseInventory();
        }
        else
        {
            OpenInventory();
        }
    }

    public void OpenInventory()
    {
        if (inventoryOpen || inventoryPanel == null || !CanOpen)
            return;

        previousTimeScale = Time.timeScale;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        inventoryOpen = true;

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        inventoryPanel.SetActive(true);

        selectedSlot = SlotHasFuse(FuseSlot) ? FuseSlot : -1;
        RefreshInventory();
    }

    public void CloseInventory()
    {
        if (!inventoryOpen)
            return;

        inventoryOpen = false;

        if (inventoryPanel != null)
            inventoryPanel.SetActive(false);

        Time.timeScale = previousTimeScale;

        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }

    public void SelectSlot(int index)
    {
        if (index < 0 || index >= slots.Length)
            return;

        selectedSlot = index;

        RefreshSelection();
        UpdateDetails();
    }

    void RefreshInventory()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            InventorySlot slot = slots[i];

            if (slot == null)
                continue;

            bool occupied = SlotHasFuse(i);
            ShowItemIcon(slot.icon, occupied);
            if (slot.quantityText != null)
                GameLanguage.SetText(slot.quantityText, occupied ? "x1" : "");
        }

        if (fuseLabel != null)
            fuseLabel.gameObject.SetActive(SlotHasFuse(FuseSlot));
        RefreshSelection();
        UpdateDetails();
    }

    void RefreshSelection()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null &&
                slots[i].outline != null)
            {
                slots[i].outline.enabled =
                    i == selectedSlot;
            }
        }
    }

    void UpdateDetails()
    {
        bool hasFuse = SlotHasFuse(selectedSlot);
        if (detailsName != null)
            GameLanguage.SetText(detailsName, hasFuse ? "SPARE FUSE" : "EMPTY SLOT");
        if (detailsDescription != null)
            GameLanguage.SetText(detailsDescription, hasFuse
                ? "A replacement fuse for the generator."
                : "Select an item to view details.");
        if (detailsQuantity != null)
            GameLanguage.SetText(detailsQuantity, hasFuse ? "QUANTITY: 1" : "");
        ShowItemIcon(detailsIcon, hasFuse);
    }

    private void ShowItemIcon(Image image, bool visible)
    {
        if (image == null)
            return;
        image.sprite = visible ? fuseSprite : null;
        image.preserveAspect = true;
        image.enabled = image.sprite != null;
    }

    private bool SlotHasFuse(int index) =>
        index == FuseSlot && forestPuzzle != null && forestPuzzle.CarriesSpareFuse;

    void OnDestroy()
    {
        if (fuseSprite != null)
            Destroy(fuseSprite);
        // Khong de game bi ket o timeScale = 0
        if (inventoryOpen)
            Time.timeScale = previousTimeScale;
    }
}
