using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

/// <summary>
/// Tracks missing-part slots in separate phases, each with its own completion event.
/// MissingPartSlot calls CheckCompleted() after every successful install.
/// </summary>
public class MissingObjectPuzzle : MonoBehaviour
{
    [Header("Phase 1: Fuses")]
    // FormerlySerializedAs keeps your existing slots and events from before the split
    [FormerlySerializedAs("slots")]
    [SerializeField] private MissingPartSlot[] fuseSlots;

    [FormerlySerializedAs("onPuzzleCompleted")]
    [SerializeField] private UnityEvent onFusesCompleted;

    [Header("Phase 2: Other parts (disks, cable...)")]
    [SerializeField] private MissingPartSlot[] otherSlots;
    [SerializeField] private UnityEvent onOthersCompleted;

    [Header("Everything Done")]
    [Tooltip("Fires once when every phase that has slots is complete.")]
    [SerializeField] private UnityEvent onAllCompleted;

    private bool fusesCompleted;
    private bool othersCompleted;
    private bool allCompleted;

    public bool FusesCompleted => fusesCompleted;
    public bool OthersCompleted => othersCompleted;
    public bool AllCompleted => allCompleted;

    public void CheckCompleted()
    {
        if (!fusesCompleted && AllFilled(fuseSlots))
        {
            fusesCompleted = true;
            onFusesCompleted?.Invoke();
        }

        if (!othersCompleted && AllFilled(otherSlots))
        {
            othersCompleted = true;
            onOthersCompleted?.Invoke();
        }

        if (allCompleted)
            return;

        bool hasFuses = HasSlots(fuseSlots);
        bool hasOthers = HasSlots(otherSlots);

        if (!hasFuses && !hasOthers)
            return;

        bool fusesDone = !hasFuses || fusesCompleted;
        bool othersDone = !hasOthers || othersCompleted;

        if (fusesDone && othersDone)
        {
            allCompleted = true;
            onAllCompleted?.Invoke();
        }
    }

    // True only if the group has slots and all of them are filled
    private static bool AllFilled(MissingPartSlot[] group)
    {
        if (!HasSlots(group))
            return false;

        foreach (MissingPartSlot slot in group)
        {
            if (slot != null && !slot.IsFilled)
                return false;
        }

        return true;
    }

    private static bool HasSlots(MissingPartSlot[] group)
    {
        if (group == null)
            return false;

        foreach (MissingPartSlot slot in group)
        {
            if (slot != null)
                return true;
        }

        return false;
    }
}
