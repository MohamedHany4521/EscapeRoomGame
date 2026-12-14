using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Outline))]
public class Interactable : MonoBehaviour, IInteractable
{
    [SerializeField] private Outline outline;
    [SerializeField] private UnityEvent onInteract;
    [SerializeField] private string interactionPrompt = "Press E to interact";
    [SerializeField] private UI promptUi; // optional: auto-found if empty
    [SerializeField] private InteractableType interactionType;

    private static UI cachedUi;
    private bool isInvoking;

    public string InteractionPrompt => interactionPrompt;
    public virtual bool IsInteractable => isActiveAndEnabled;
    public InteractableType InteractionType => interactionType;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => cachedUi = null;

    private void Awake()
    {
        if (promptUi != null) return;

        if (cachedUi == null)
            cachedUi = FindFirstObjectByType<UI>(FindObjectsInactive.Include); // Unity 2023+/6
                                                                               // cachedUi = FindObjectOfType<UI>(true);                          // older Unity

        promptUi = cachedUi;

        if (promptUi == null)
            Debug.LogWarning($"{name}: no UI script found in scene", this);
    }

    private void OnEnable()
    {
        if (outline == null)
        {
            outline = GetComponent<Outline>();

            if (outline == null)
                outline = GetComponentInChildren<Outline>(true);
        }

        HideOutline();
    }

    private void OnDisable()
    {
        HideOutline();
    }

    public void ShowOutline()
    {
        if (outline != null)
            outline.enabled = true;

        if (promptUi != null)
            promptUi.SetInteractionText(interactionPrompt);
    }

    public void HideOutline()
    {
        if (outline != null)
            outline.enabled = false;

        if (promptUi != null)
            promptUi.ClearInteractionText();
    }

    public virtual void Interact()
    {
        if (!IsInteractable || isInvoking)
            return;

        isInvoking = true;

        try
        {
            onInteract?.Invoke();
        }
        finally
        {
            isInvoking = false;
        }
    }
}