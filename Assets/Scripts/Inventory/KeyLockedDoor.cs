using System.Collections;
using UnityEngine;

/// <summary>
/// Controls a door in the escape room. Toggles open/closed on interact.
/// Implements IInteractable for interaction via PlayerInteraction raycast.
/// If requiresKey is true, the key must be in PlayerInventory for the first unlock only.
/// Only animates the movable door panel child (SM_Door_01), keeping the frame stationary.
/// </summary>
public class KeyLockedDoor : MonoBehaviour, IInteractable
{
    [Header("Key Configuration")]
    [Tooltip("The unique ItemID required in PlayerInventory to unlock this door.")]
    [SerializeField] private string requiredKeyID = "Key_Door1";

    [Tooltip("If false, the door opens without a key.")]
    [SerializeField] private bool requiresKey = false;

    [Tooltip("If true, the door cannot be opened at all (jammed/blocked), even with the key.")]
    [SerializeField] private bool cantOpen = false;

    [Header("Door References")]
    [Tooltip("The movable door panel child Transform (SM_Door_01). Frame remains stationary.")]
    [SerializeField] private Transform doorPanel;

    [Tooltip("The BoxCollider on the door panel that blocks passage when closed and moves when open.")]
    [SerializeField] private BoxCollider doorPanelCollider;

    [Tooltip("The static MeshCollider on the door frame.")]
    [SerializeField] private MeshCollider doorFrameCollider;

    [Tooltip("Outline component for interaction visual feedback.")]
    [SerializeField] private Outline outline;

    [Header("Animation Settings")]
    [Tooltip("Local axis of rotation around the panel hinge pivot. (0,0,1) corresponds to World Up.")]
    [SerializeField] private Vector3 rotationAxis = Vector3.forward;

    [Tooltip("Angle in degrees to swing the door open.")]
    [SerializeField] private float openAngle = 90f;

    [Tooltip("Duration in seconds for the open/close animation.")]
    [SerializeField] private float openDuration = 1.2f;

    [Header("State")]
    [SerializeField] private bool isLocked = true;
    [SerializeField] private bool isOpen = false;

    [Header("Interaction Types")]
    [Tooltip("Interaction type used while the door can be opened.")]
    [SerializeField] private InteractableType openState;

    [Tooltip("Interaction type used while the door is locked (cantOpen = true).")]
    [SerializeField] private InteractableType closeState;
    [Header("Interaction Prompt")]
    [SerializeField] private string interactionPrompt;
    [SerializeField] private UI promptUi;

    public string InteractionPrompt => interactionPrompt;
    public InteractableType InteractionType => cantOpen ? closeState : openState;

    private bool isOpening = false;
    private Quaternion closedLocalRotation;

    public bool IsLocked => isLocked;
    public bool IsOpen => isOpen;
    public bool CantOpen => cantOpen;

    // Call from other scripts/UnityEvents to block or allow opening
    public void SetCantOpen(bool value)
    {
        cantOpen = value;
    }

    // Unlocks the door: cantOpen = false, interaction type switches back to openState
    public void UnlockDoor()
    {
        cantOpen = false;
    }
    public bool IsInteractable => !isOpening && enabled && gameObject.activeInHierarchy;

    private void Awake()
    {
        // 1. Locate door panel child if not explicitly assigned
        if (doorPanel == null)
        {
            Transform found = transform.Find("SM_Door_01");
            if (found == null)
            {
                foreach (Transform child in GetComponentsInChildren<Transform>(true))
                {
                    if (child != transform && child.name.Equals("SM_Door_01", System.StringComparison.OrdinalIgnoreCase))
                    {
                        found = child;
                        break;
                    }
                }
            }

            doorPanel = found != null ? found : transform;
        }

        // 2. Cache closed rotation
        if (doorPanel != null)
        {
            closedLocalRotation = doorPanel.localRotation;
        }

        // 3. Configure/ensure door panel BoxCollider
        if (doorPanelCollider == null && doorPanel != null)
        {
            doorPanelCollider = doorPanel.GetComponent<BoxCollider>();
            if (doorPanelCollider == null)
            {
                doorPanelCollider = doorPanel.gameObject.AddComponent<BoxCollider>();
                doorPanelCollider.center = new Vector3(-0.324f, 0f, 0.003f);
                doorPanelCollider.size = new Vector3(0.66f, 0.20f, 1.47f);
            }
        }

        // 4. Configure/ensure frame MeshCollider (do not automatically add one)
        if (doorFrameCollider == null)
        {
            doorFrameCollider = GetComponent<MeshCollider>();
        }

        // 5. Configure/ensure Outline
        if (outline == null)
        {
            if (doorPanel != null)
                outline = doorPanel.GetComponent<Outline>();

            if (outline == null)
                outline = GetComponent<Outline>();

            if (outline == null && doorPanel != null)
                outline = doorPanel.gameObject.AddComponent<Outline>();
        }

        if (outline != null)
        {
            outline.enabled = false;
        }
    }

    private void Start()
    {
        if (outline != null)
        {
            outline.enabled = false;
        }
    }

    public void ShowOutline()
    {
        if (!IsInteractable)
            return;

        if (outline == null && doorPanel != null)
            outline = doorPanel.GetComponent<Outline>();

        if (outline != null)
            outline.enabled = true;

        if (promptUi == null)
            promptUi = FindFirstObjectByType<UI>();

        if (promptUi == null)
            return;

        string prompt;
        if (isOpen)
        {
            prompt = "Press E to close";
        }
        else if (cantOpen)
        {
            prompt = "Can't open";
        }
        else if (requiresKey && isLocked)
        {
            PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();
            prompt = inventory != null && inventory.HasItem(requiredKeyID)
                ? GetOpenPrompt()
                : "Locked";
        }
        else
        {
            prompt = GetOpenPrompt();
        }

        promptUi.SetInteractionText(prompt);
    }

    private string GetOpenPrompt()
    {
        return string.IsNullOrWhiteSpace(interactionPrompt)
            ? "Press E to open"
            : interactionPrompt;
    }

    public void HideOutline()
    {
        if (outline != null)
            outline.enabled = false;

        if (promptUi != null)
            promptUi.ClearInteractionText();
    }

    public void Interact()
    {
        if (!IsInteractable)
        {
            return;
        }

        // Close: no key needed
        if (isOpen)
        {
            StartCoroutine(SwingDoorRoutine(closedLocalRotation, false));
            return;
        }

        // Can't open: blocked regardless of key
        if (cantOpen)
        {
            Debug.Log($"KeyLockedDoor on '{gameObject.name}': Door can't be opened.", this);
            return;
        }

        // Open: key check only while still locked
        if (requiresKey && isLocked)
        {
            PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();
            if (inventory == null)
            {
                Debug.LogWarning($"KeyLockedDoor on '{gameObject.name}': No PlayerInventory found in scene. Cannot verify key '{requiredKeyID}'.", this);
                return;
            }

            if (!inventory.HasItem(requiredKeyID))
            {
                Debug.LogWarning($"KeyLockedDoor on '{gameObject.name}': Door is locked. Requires key '{requiredKeyID}'.", this);
                return;
            }
        }

        isLocked = false;

        Quaternion openRot = closedLocalRotation * Quaternion.AngleAxis(openAngle, rotationAxis);
        StartCoroutine(SwingDoorRoutine(openRot, true));
    }

    private IEnumerator SwingDoorRoutine(Quaternion targetRot, bool opening)
    {
        isOpening = true;
        HideOutline();

        // Collider off for the whole swing (open or close)
        if (doorPanelCollider != null)
        {
            doorPanelCollider.enabled = false;
        }

        Quaternion startRot = doorPanel.localRotation;
        float elapsed = 0f;

        while (elapsed < openDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / openDuration);
            doorPanel.localRotation = Quaternion.Slerp(startRot, targetRot, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        doorPanel.localRotation = targetRot;
        isOpening = false;
        isOpen = opening;

        // Collider back on after the swing (open or closed)
        if (doorPanelCollider != null)
        {
            doorPanelCollider.enabled = true;
        }
    }

    private void OnDisable()
    {
        HideOutline();
    }
}