using FalseExit.Screens;
using UnityEngine;

public class MissingPartSlot : MonoBehaviour, IPuzzleClickable
{
    [SerializeField] private string requiredItemID;
    [SerializeField] private GameObject placedPartVisual;


    private bool isFilled;

    public bool IsFilled => isFilled;
    public string RequiredItemID => requiredItemID;
    public string RequiredItemName => requiredItemID?.ToLowerInvariant() switch
    {
        "fuse_1" => "Red Fuse",
        "fuse_2" => "Green Fuse",
        "fuse_3" => "Yellow Fuse",
        "disk_1" => "Blue Disk",
        "disk_2" => "Red Disk",
        "disk_3" => "Yellow Disk",
        "cable" => "Cable",
        _ => requiredItemID
    };

    public bool IsInteractable => enabled && gameObject.activeInHierarchy && !isFilled;

    private void Awake()
    {
        if (placedPartVisual != null)
            placedPartVisual.SetActive(false);
    }

    public void OnPuzzleClick()
    {
        Interact();
    }

    public void Interact()
    {
        if (!IsInteractable)
            return;

        if (string.IsNullOrWhiteSpace(requiredItemID))
        {
            Debug.LogError($"MissingPartSlot on '{gameObject.name}' has no required item ID assigned.", this);
            return;
        }

        InventoryUIController.OpenForSlot(this);
    }

    public bool TryInstallItem(string itemID, out string message)
    {
        if (!IsInteractable)
        {
            message = "This slot is already filled.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(requiredItemID))
        {
            message = "This slot has no required item configured.";
            Debug.LogError($"MissingPartSlot on '{gameObject.name}' has no required item ID assigned.", this);
            return false;
        }

        if (placedPartVisual == null)
        {
            message = "This slot has no part visual configured.";
            Debug.LogError($"MissingPartSlot on '{gameObject.name}' has no placed part visual assigned.", this);
            return false;
        }

        if (string.IsNullOrWhiteSpace(itemID) || !string.Equals(itemID, requiredItemID, System.StringComparison.OrdinalIgnoreCase))
        {
            message = $"Wrong part. This slot needs {RequiredItemName}, not '{itemID}'. The item remains in your inventory.";
            return false;
        }

        PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();
        if (inventory == null)
        {
            message = "No PlayerInventory was found in the scene.";
            Debug.LogWarning($"MissingPartSlot on '{gameObject.name}': No PlayerInventory found.", this);
            return false;
        }

        if (!inventory.RemoveItem(requiredItemID))
        {
            message = $"'{requiredItemID}' is no longer in your inventory.";
            return false;
        }

        placedPartVisual.SetActive(true);
        isFilled = true;
        UpdateAIScreen();
        FindFirstObjectByType<MissingObjectPuzzle>()?.CheckCompleted();
        message = $"Installed '{requiredItemID}'.";
        return true;
    }

    private void UpdateAIScreen()
    {
        string itemID = requiredItemID.Trim().ToLowerInvariant();
        int fuseSlot = itemID switch
        {
            "fuse_1" => 1,
            "fuse_2" => 2,
            "fuse_3" => 3,
            _ => 0
        };
        int diskSlot = itemID switch
        {
            "disk_1" => 1,
            "disk_2" => 2,
            "disk_3" => 3,
            _ => 0
        };
        bool isCable = itemID == "cable";

        if (fuseSlot == 0 && diskSlot == 0 && !isCable)
            return;

        AIScreenController screen = FindFirstObjectByType<AIScreenController>();
        if (screen == null)
        {
            Debug.LogWarning($"MissingPartSlot on '{gameObject.name}': No AIScreenController found. The part was installed, but the AI display was not updated.", this);
            return;
        }

        if (fuseSlot != 0)
            screen.SetFuse(fuseSlot, true);
        else if (diskSlot != 0)
            screen.SetDisk(diskSlot, true);
        else
        {
            screen.SetLink(AIScreenController.LinkNode.CORE, true);
        }
    }
}
