using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FPC_CPP.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class InventoryUIController : MonoBehaviour
{
    private sealed class ItemButtonView
    {
        public Button Button;
        public Image Icon;
        public TMP_Text Label;
    }

    private const int InitialItemButtonCount = 7;
    private const string UiResourceRoot = "UI/";
    private static InventoryUIController instance;

    private readonly List<ItemButtonView> itemButtons = new List<ItemButtonView>();
    private readonly List<InventoryItem> visibleItems = new List<InventoryItem>();

    private PlayerInventory playerInventory;
    private PlayerController_ControladorDelJugador playerController;
    private PlayerInteraction playerInteraction;
    private Canvas crosshairCanvas;
    private GameObject panelRoot;
    private TMP_Text slotText;
    private TMP_Text statusText;
    private Sprite dialoguePanelSprite;
    private Sprite sectionHeaderSprite;
    private Sprite dividerSprite;
    private Sprite normalButtonSprite;
    private Sprite hoverButtonSprite;
    private Sprite pressedButtonSprite;
    private Sprite disabledButtonSprite;
    private Sprite normalSlotSprite;
    private Sprite selectedSlotSprite;
    private bool isOpen;
    private bool savedPlayerControllerEnabled;
    private bool savedPlayerInteractionEnabled;
    private bool savedCrosshairEnabled;
    private CursorLockMode savedCursorLockMode;
    private bool savedCursorVisible;
    private MissingPartSlot targetSlot;

    public static bool IsOpen => instance != null && instance.isOpen;
    public static bool BlocksPuzzleInput => IsOpen || instance != null && instance.closedFrame == Time.frameCount;

    private int closedFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateInventoryPanel()
    {
        if (instance != null || FindFirstObjectByType<InventoryUIController>() != null)
            return;

        GameObject controllerObject = new GameObject("[InventoryUIController]");
        controllerObject.AddComponent<InventoryUIController>();
    }

    public static void OpenForSlot(MissingPartSlot slot)
    {
        if (slot == null || !slot.IsInteractable)
            return;

        if (instance == null)
        {
            GameObject controllerObject = new GameObject("[InventoryUIController]");
            instance = controllerObject.AddComponent<InventoryUIController>();
        }

        instance.Open(slot);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogError("InventoryUIController: More than one inventory UI controller exists in the scene.", this);
            enabled = false;
            return;
        }

        instance = this;
        ResolveReferences();
        BuildInventoryUI();
    }

    private void Update()
    {
        if (isOpen && Input.GetKeyDown(KeyCode.Escape))
            CloseInventory();
    }

    private void ResolveReferences()
    {
        playerInventory = FindFirstObjectByType<PlayerInventory>();
        playerController = FindFirstObjectByType<PlayerController_ControladorDelJugador>();
        playerInteraction = FindFirstObjectByType<PlayerInteraction>();

        GameObject crosshairObject = GameObject.Find("CrosshairCanvas");
        if (crosshairObject != null)
            crosshairCanvas = crosshairObject.GetComponent<Canvas>();
    }

    private void BuildInventoryUI()
    {
        dialoguePanelSprite = LoadUiSprite("Panels/dialogue_panel");
        sectionHeaderSprite = LoadUiSprite("Panels/section_header");
        dividerSprite = LoadUiSprite("Panels/divider");
        normalButtonSprite = LoadUiSprite("Buttons/button_normal");
        hoverButtonSprite = LoadUiSprite("Buttons/button_hover");
        pressedButtonSprite = LoadUiSprite("Buttons/button_pressed");
        disabledButtonSprite = LoadUiSprite("Buttons/button_disabled");
        normalSlotSprite = LoadUiSprite("Inventory/slot_normal");
        selectedSlotSprite = LoadUiSprite("Inventory/slot_selected");

        GameObject canvasObject = new GameObject("InventoryCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        if (EventSystem.current == null)
        {
            GameObject eventSystemObject = new GameObject("InventoryEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystemObject.transform.SetParent(transform, false);
        }

        panelRoot = CreateRect("InventoryOverlay", canvasObject.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero);
        Image overlay = panelRoot.AddComponent<Image>();
        overlay.color = new Color(0.008f, 0.018f, 0.032f, 0.78f);
        overlay.raycastTarget = true;

        GameObject window = CreateRect("InventoryWindow", panelRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1400f, 1720f));
        Image windowImage = window.AddComponent<Image>();
        windowImage.sprite = dialoguePanelSprite;
        windowImage.color = Color.white;
        windowImage.raycastTarget = false;

        GameObject content = CreateRect("InventoryContent", window.transform, new Vector2(0.028f, 0.263f), new Vector2(0.972f, 0.737f), new Vector2(0.5f, 0.5f), Vector2.zero);
        CreateSquareDecorativeImage("InventoryHeader", content.transform, new Vector2(0.27f, 0.92f), 560f, sectionHeaderSprite);
        CreateText("InventoryTitle", content.transform, "PARTS INVENTORY", 24f, FontStyles.Bold, Color.white,
            new Vector2(0.035f, 0.885f), new Vector2(0.49f, 0.955f), TextAlignmentOptions.Center);
        slotText = CreateText("InventorySlotPrompt", content.transform, string.Empty, 23f, FontStyles.Bold, new Color(0.62f, 0.88f, 1f),
            new Vector2(0.54f, 0.89f), new Vector2(0.90f, 0.98f), TextAlignmentOptions.Center);

        GameObject gridObject = CreateRect("ItemGrid", content.transform, new Vector2(0.07f, 0.26f), new Vector2(0.93f, 0.82f), new Vector2(0.5f, 0.5f), Vector2.zero);
        GridLayoutGroup grid = gridObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(250f, 210f);
        grid.spacing = new Vector2(16f, 14f);
        grid.padding = new RectOffset(8, 8, 8, 8);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.UpperCenter;

        for (int i = 0; i < InitialItemButtonCount; i++)
            itemButtons.Add(CreateItemButton(i, gridObject.transform));

        CreateSquareDecorativeImage("InventoryStatusBackground", content.transform, new Vector2(0.5f, 0.16f), 650f, sectionHeaderSprite);
        statusText = CreateText("InventoryStatus", content.transform, string.Empty, 19f, FontStyles.Bold, Color.white,
            new Vector2(0.25f, 0.125f), new Vector2(0.75f, 0.195f), TextAlignmentOptions.Center);

        CreateSquareDecorativeImage("InventoryFooterDivider", content.transform, new Vector2(0.5f, 0.075f), 1100f, dividerSprite);
        CreateText("InventoryHelp", content.transform, "CLICK A PART TO INSTALL  |  ESC: CLOSE", 15f, FontStyles.Normal,
            new Color(0.72f, 0.82f, 0.91f), new Vector2(0.20f, 0.015f), new Vector2(0.80f, 0.07f), TextAlignmentOptions.Center);

        CreateCloseButton(content.transform);
        panelRoot.SetActive(false);
    }

    private static Sprite LoadUiSprite(string assetPath)
    {
        string resourcePath = UiResourceRoot + assetPath;
        Sprite sprite = Resources.Load<Sprite>(resourcePath);
        if (sprite == null)
        {
            Sprite[] sprites = Resources.LoadAll<Sprite>(resourcePath);
            if (sprites.Length > 0)
                sprite = sprites[0];
        }

        if (sprite == null)
            Debug.LogError($"InventoryUIController: UI sprite resource '{resourcePath}' could not be loaded.");

        return sprite;
    }

    private static void CreateSquareDecorativeImage(string objectName, Transform parent, Vector2 anchor, float size, Sprite sprite)
    {
        GameObject imageObject = CreateRect(objectName, parent, anchor, anchor, new Vector2(0.5f, 0.5f), new Vector2(size, size));
        Image image = imageObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = Color.white;
        image.raycastTarget = false;
    }

    private static GameObject CreateRect(string objectName, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size)
    {
        GameObject result = new GameObject(objectName, typeof(RectTransform));
        result.transform.SetParent(parent, false);
        RectTransform rect = result.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        return result;
    }

    private static TMP_Text CreateText(string objectName, Transform parent, string text, float fontSize, FontStyles style, Color color,
        Vector2 anchorMin, Vector2 anchorMax, TextAlignmentOptions alignment)
    {
        GameObject textObject = CreateRect(objectName, parent, anchorMin, anchorMax, new Vector2(0.5f, 0.5f), Vector2.zero);
        TMP_Text label = textObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = fontSize;
        label.fontStyle = style;
        label.color = color;
        label.alignment = alignment;
        label.raycastTarget = false;
        return label;
    }

    private void CreateCloseButton(Transform parent)
    {
        Vector2 closeButtonAnchor = new Vector2(0.93f, 0.92f);
        GameObject buttonObject = CreateRect("CloseInventoryButton", parent, closeButtonAnchor, closeButtonAnchor, new Vector2(0.5f, 0.5f), new Vector2(128f, 128f));
        Image image = buttonObject.AddComponent<Image>();
        image.sprite = normalButtonSprite;
        image.preserveAspect = false;
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.SpriteSwap;
        button.spriteState = new SpriteState
        {
            highlightedSprite = hoverButtonSprite,
            pressedSprite = pressedButtonSprite,
            disabledSprite = disabledButtonSprite
        };
        button.onClick.AddListener(CloseInventory);
        CreateText("CloseLabel", buttonObject.transform, "CLOSE", 16f, FontStyles.Bold, Color.white,
            Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
    }

    private ItemButtonView CreateItemButton(int index, Transform parent)
    {
        GameObject buttonObject = CreateRect("ItemButton_" + index, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero);
        Image background = buttonObject.AddComponent<Image>();
        background.sprite = normalSlotSprite;
        background.preserveAspect = false;
        background.raycastTarget = true;

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.SpriteSwap;
        button.spriteState = new SpriteState
        {
            highlightedSprite = selectedSlotSprite,
            pressedSprite = selectedSlotSprite,
            disabledSprite = normalSlotSprite
        };
        int buttonIndex = index;
        button.onClick.AddListener(() => SelectItem(buttonIndex));

        GameObject iconObject = CreateRect("ItemIcon", buttonObject.transform, new Vector2(0.27f, 0.33f), new Vector2(0.73f, 0.87f), new Vector2(0.5f, 0.5f), Vector2.zero);
        Image icon = iconObject.AddComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        TMP_Text label = CreateText("ItemName", buttonObject.transform, string.Empty, 17f, FontStyles.Bold, Color.white,
            new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.27f), TextAlignmentOptions.Center);

        return new ItemButtonView { Button = button, Icon = icon, Label = label };
    }

    private void Open(MissingPartSlot slot)
    {
        if (slot == null || !slot.IsInteractable)
            return;

        ResolveReferences();
        targetSlot = slot;

        savedPlayerControllerEnabled = playerController != null && playerController.enabled;
        savedPlayerInteractionEnabled = playerInteraction != null && playerInteraction.enabled;
        savedCrosshairEnabled = crosshairCanvas != null && crosshairCanvas.enabled;
        savedCursorLockMode = Cursor.lockState;
        savedCursorVisible = Cursor.visible;

        if (playerController != null)
            playerController.enabled = false;
        if (playerInteraction != null)
            playerInteraction.enabled = false;
        if (crosshairCanvas != null)
            crosshairCanvas.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        panelRoot.SetActive(true);
        isOpen = true;
        RefreshItems();

        slotText.text = $"INSTALL: {slot.RequiredItemName.ToUpperInvariant()}";
        if (playerInventory == null)
            SetStatus("Inventory is unavailable. The scene needs a PlayerInventory component.", new Color(1f, 0.38f, 0.35f));
        else if (visibleItems.Count == 0)
            SetStatus("Your inventory is empty. Collect parts, then choose one here.", new Color(1f, 0.78f, 0.35f));
        else
            SetStatus("Click the part that belongs in this slot.", Color.white);
    }

    private void RefreshItems()
    {
        visibleItems.Clear();
        if (playerInventory != null)
        {
            visibleItems.AddRange(playerInventory.GetItems().Where(item => item != null));
            visibleItems.Sort((left, right) =>
            {
                int nameOrder = string.Compare(left.DisplayName, right.DisplayName, System.StringComparison.OrdinalIgnoreCase);
                return nameOrder != 0 ? nameOrder : string.Compare(left.ItemID, right.ItemID, System.StringComparison.OrdinalIgnoreCase);
            });
        }

        Transform grid = panelRoot.transform.Find("ItemGrid");
        while (itemButtons.Count < visibleItems.Count)
            itemButtons.Add(CreateItemButton(itemButtons.Count, grid));

        for (int i = 0; i < itemButtons.Count; i++)
        {
            bool hasItem = i < visibleItems.Count;
            ItemButtonView view = itemButtons[i];
            view.Button.gameObject.SetActive(hasItem);
            if (!hasItem)
                continue;

            InventoryItem item = visibleItems[i];
            view.Label.text = string.IsNullOrWhiteSpace(item.DisplayName) ? item.ItemID : item.DisplayName;
            view.Icon.sprite = item.Icon;
            view.Icon.enabled = item.Icon != null;
        }
    }

    private void SelectItem(int index)
    {
        if (!isOpen || targetSlot == null || index < 0 || index >= visibleItems.Count)
            return;

        InventoryItem item = visibleItems[index];
        if (!string.Equals(item.ItemID, targetSlot.RequiredItemID, System.StringComparison.OrdinalIgnoreCase))
        {
            string wrongItemName = string.IsNullOrWhiteSpace(item.DisplayName) ? item.ItemID : item.DisplayName;
            SetStatus($"Wrong part: {wrongItemName} does not fit this slot. It needs {targetSlot.RequiredItemName}. Your item was not used.",
                new Color(1f, 0.38f, 0.35f));
            return;
        }

        if (!targetSlot.TryInstallItem(item.ItemID, out string message))
        {
            SetStatus(message, new Color(1f, 0.38f, 0.35f));
            return;
        }

        string installedName = string.IsNullOrWhiteSpace(item.DisplayName) ? item.ItemID : item.DisplayName;
        SetStatus($"Installed {installedName} in {targetSlot.name}.", new Color(0.45f, 0.95f, 0.63f));
        targetSlot = null;
        RefreshItems();
        StartCoroutine(CloseAfterSuccess());
    }

    private IEnumerator CloseAfterSuccess()
    {
        yield return new WaitForSecondsRealtime(1.1f);
        CloseInventory();
    }

    private void SetStatus(string message, Color color)
    {
        statusText.text = message;
        statusText.color = color;
    }

    private void CloseInventory()
    {
        if (!isOpen)
            return;

        isOpen = false;
        closedFrame = Time.frameCount;
        panelRoot.SetActive(false);

        if (playerController != null)
            playerController.enabled = savedPlayerControllerEnabled;
        if (playerInteraction != null)
            playerInteraction.enabled = savedPlayerInteractionEnabled;
        if (crosshairCanvas != null)
            crosshairCanvas.enabled = savedCrosshairEnabled;

        Cursor.lockState = savedCursorLockMode;
        Cursor.visible = savedCursorVisible;
        targetSlot = null;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
