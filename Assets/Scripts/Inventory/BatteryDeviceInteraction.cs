using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Controls a battery-powered device in the escape room.
/// Implements IInteractable for interaction via the PlayerInteraction raycast system.
/// Requires Battery_Device1 in PlayerInventory to activate.
/// Updates the status display to OFF (Red) at startup and ONLINE (Green) upon activation.
/// Ensures the battery is only consumed when the device is successfully powered,
/// and prevents duplicate activation.
/// </summary>
public class BatteryDeviceInteraction : MonoBehaviour, IInteractable
{
    [Header("Battery Configuration")]
    [Tooltip("The unique ItemID required in PlayerInventory to power this device.")]
    [SerializeField] private string requiredBatteryID = "Battery_Device1";

    [Header("Events")]
    [Tooltip("Event invoked when the device is successfully powered by the battery.")]
    [SerializeField] private UnityEvent onDevicePowered;

    [Header("State")]
    [Tooltip("Whether the device is currently powered.")]
    [SerializeField] private bool isPowered = false;

    [Header("Display & Visual Feedback")]
    [Tooltip("Outline component for interaction visual feedback.")]
    [SerializeField] private Outline outline;

    [Tooltip("TextMeshPro component displaying device status (e.g. OFF / ONLINE).")]
    [SerializeField] private TMP_Text statusText;

    [Tooltip("Text displayed when the device has no power.")]
    [SerializeField] private string unpoweredText = "OFF";

    [Tooltip("Text displayed after the device is successfully powered.")]
    [SerializeField] private string poweredText = "ONLINE";

    [Tooltip("Display text color when unpowered.")]
    [SerializeField] private Color unpoweredColor = new Color(1f, 0.042f, 0.042f, 1f);

    [Tooltip("Display text color when powered.")]
    [SerializeField] private Color poweredColor = new Color(0.1f, 1f, 0.1f, 1f);

    [Tooltip("Optional GameObject enabled when powered (e.g., indicator light, screen).")]
    [SerializeField] private GameObject poweredVisualIndicator;

    public bool IsPowered => isPowered;
    [Header("Interaction Type")]
    [SerializeField] private InteractableType interactionType = InteractableType.Adjust;

    public bool IsInteractable => !isPowered && enabled && gameObject.activeInHierarchy;
    public InteractableType InteractionType => interactionType;
    public string RequiredBatteryID => requiredBatteryID;
    public UnityEvent OnDevicePowered => onDevicePowered;

    private void Awake()
    {
        // 1. Locate Outline if not explicitly assigned
        if (outline == null)
        {
            outline = GetComponent<Outline>();
            if (outline == null)
            {
                outline = GetComponentInChildren<Outline>();
            }
        }

        if (outline != null)
        {
            outline.enabled = false;
        }

        // 2. Locate TMP_Text in children if not assigned
        if (statusText == null)
        {
            statusText = GetComponentInChildren<TMP_Text>();
        }

        // 3. Initialize display state (shows OFF in unpoweredColor)
        UpdateDisplay();
    }

    private void Start()
    {
        if (outline != null)
        {
            outline.enabled = false;
        }

        UpdateDisplay();
    }

    public void ShowOutline()
    {
        if (outline == null)
        {
            outline = GetComponent<Outline>();
        }

        if (outline != null && IsInteractable)
        {
            outline.enabled = true;
        }
    }

    public void HideOutline()
    {
        if (outline != null)
        {
            outline.enabled = false;
        }
    }

    /// <summary>
    /// Handles player interaction via E-key or left-click raycast.
    /// Safe activation sequence:
    /// 1. Prevents duplicate activation.
    /// 2. Validates PlayerInventory presence.
    /// 3. Checks whether player owns the required battery (logs feedback if missing).
    /// 4. Consumes the battery from PlayerInventory.
    /// 5. Powers on the device and updates the display to ONLINE (Green).
    /// 6. Invokes onDevicePowered inside safe error handling for external listeners.
    /// </summary>
    public void Interact()
    {
        // 1. Guard against duplicate activation or interacting when disabled
        if (!IsInteractable || isPowered)
        {
            return;
        }

        // 2. Locate player inventory
        PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();
        if (inventory == null)
        {
            Debug.LogWarning($"BatteryDeviceInteraction on '{gameObject.name}': No PlayerInventory found in scene. Cannot verify battery '{requiredBatteryID}'.", this);
            return;
        }

        // 3. Check if player has the required battery
        if (!inventory.HasItem(requiredBatteryID))
        {
            Debug.LogWarning($"BatteryDeviceInteraction on '{gameObject.name}': Device has no power. Requires '{requiredBatteryID}' in inventory to activate.", this);
            return;
        }

        // 4. Consume the battery from inventory
        bool removed = inventory.RemoveItem(requiredBatteryID);
        if (!removed)
        {
            Debug.LogWarning($"BatteryDeviceInteraction on '{gameObject.name}': Failed to consume '{requiredBatteryID}' from inventory. Activation aborted.", this);
            return;
        }

        // 5. Activate device and update visual display
        isPowered = true;
        HideOutline();
        UpdateDisplay();
        Debug.Log($"BatteryDeviceInteraction on '{gameObject.name}': Battery '{requiredBatteryID}' consumed. Device successfully powered!", this);

        // 6. Notify external listeners safely
        try
        {
            onDevicePowered?.Invoke();
        }
        catch (Exception ex)
        {
            Debug.LogError($"BatteryDeviceInteraction on '{gameObject.name}': Exception in onDevicePowered listener: {ex.Message}", this);
        }
    }

    /// <summary>
    /// Updates the text and color of the status display according to current power state.
    /// </summary>
    private void UpdateDisplay()
    {
        if (statusText != null)
        {
            statusText.text = isPowered ? poweredText : unpoweredText;
            statusText.color = isPowered ? poweredColor : unpoweredColor;
        }

        if (poweredVisualIndicator != null)
        {
            poweredVisualIndicator.SetActive(isPowered);
        }
    }

    private void OnDisable()
    {
        HideOutline();
    }
}
