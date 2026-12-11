using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Final door. Interact with the room key in PlayerInventory -> win (fade to Win scene).
/// Without the key it only fires onLocked (play a sound, show a message...).
/// Requires a GameEnding component in the scene to handle the win fade.
/// </summary>
public class ExitDoor : MonoBehaviour, IInteractable
{
    [Header("Key")]
    [Tooltip("ItemID of the room key in PlayerInventory.")]
    [SerializeField] private string requiredKeyID = "Key_Room";
    [Tooltip("Remove the key from the inventory when the door is used.")]
    [SerializeField] private bool consumeKey = false;

    [Header("Win")]
    [Tooltip("Handles stopping the timer and fading to the Win scene. Auto-found if empty.")]
    [SerializeField] private GameEnding gameEnding;
    [Tooltip("Wait this long after unlocking before the win fade starts (door sound/animation).")]
    [SerializeField, Min(0f)] private float winDelay = 0f;

    [Header("Visual Feedback")]
    [SerializeField] private Outline outline;
    [SerializeField] private InteractableType interactionType;
    public InteractableType InteractionType => interactionType;

    [Header("Events")]
    [Tooltip("Player has the key: play unlock sound, open animation...")]
    [SerializeField] private UnityEvent onUnlocked;
    [Tooltip("Player has no key: play locked sound, show a hint...")]
    [SerializeField] private UnityEvent onLocked;

    private bool used;

    public bool IsInteractable => !used && enabled && gameObject.activeInHierarchy;

    private void Awake()
    {
        if (outline == null)
            outline = GetComponent<Outline>();

        if (outline != null)
            outline.enabled = false;
    }

    public void ShowOutline()
    {
        if (outline != null && IsInteractable)
            outline.enabled = true;
    }

    public void HideOutline()
    {
        if (outline != null)
            outline.enabled = false;
    }

    public void Interact()
    {
        if (!IsInteractable)
            return;

        PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();
        if (inventory == null)
        {
            Debug.LogWarning($"ExitDoor on '{gameObject.name}': No PlayerInventory found in scene.", this);
            return;
        }

        if (!inventory.HasItem(requiredKeyID))
        {
            Debug.Log($"ExitDoor on '{gameObject.name}': Locked. Requires key '{requiredKeyID}'.", this);
            onLocked?.Invoke();
            return;
        }

        if (gameEnding == null)
            gameEnding = FindFirstObjectByType<GameEnding>();

        if (gameEnding == null)
        {
            Debug.LogError($"ExitDoor on '{gameObject.name}': No GameEnding found in scene. Cannot win.", this);
            return;
        }

        used = true;
        HideOutline();

        if (consumeKey)
            inventory.RemoveItem(requiredKeyID);

        onUnlocked?.Invoke();
        StartCoroutine(WinRoutine());
    }

    private IEnumerator WinRoutine()
    {
        if (winDelay > 0f)
            yield return new WaitForSeconds(winDelay);

        gameEnding.Win();
    }
}
