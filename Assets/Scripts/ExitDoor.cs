using System.Collections;
using Unity.VisualScripting.Antlr3.Runtime;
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
    [SerializeField] private InteractableType openState;
    [SerializeField] private InteractableType closeState;

    public InteractableType InteractionType => !consumeKey ? closeState : openState;

    [Header("Events")]
    [Tooltip("Player has the key: play unlock sound, open animation...")]
    [SerializeField] private UnityEvent onUnlocked;
    [Tooltip("Player has no key: play locked sound, show a hint...")]
    [SerializeField] private UnityEvent onLocked;

    [Header("Interaction Prompt")]
    [SerializeField] private UI promptUi;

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
        if (!IsInteractable)
            return;

        if (outline != null)
            outline.enabled = true;

        if (promptUi == null)
            promptUi = FindFirstObjectByType<UI>();

        if (promptUi == null)
            return;

        PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();
        bool hasKey = inventory != null && inventory.HasItem(requiredKeyID);
        promptUi.SetInteractionText(hasKey ? "Press E to open" : "Locked");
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
