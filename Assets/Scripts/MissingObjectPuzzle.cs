using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

/// <summary>
/// Tracks missing-part slots in separate phases, each with its own completion event.
/// MissingPartSlot calls CheckCompleted() after every successful install.
/// </summary>
public class MissingObjectPuzzle : MonoBehaviour
{
    [Header("Phase 1: Cable")]
    // FormerlySerializedAs keeps your existing slots and events from before the split
    [FormerlySerializedAs("Cable slot")]
    [SerializeField] private MissingPartSlot[] cableSlots;

    [FormerlySerializedAs("onPuzzleCompleted")]
    [SerializeField] private UnityEvent onCableCompleted;

    [Header("Phase 2: Disks")]
    [SerializeField] private MissingPartSlot[] DisksSlots;
    [SerializeField] private UnityEvent onDisksCompleted;

    [Header("Phase 2: Fuses")]
    [SerializeField] private MissingPartSlot[] fuseSlots;
    [SerializeField] private UnityEvent onFusesCompleted;

    [Header("Everything Done")]
    [Tooltip("Fires once when every phase that has slots is complete.")]
    [SerializeField] private UnityEvent onAllCompleted;

    private bool fusesCompleted;
    private bool disksCompleted;
    private bool cableCompleted;
    private bool allCompleted;

    public bool FusesCompleted => fusesCompleted;
    public bool DisksCompleted => disksCompleted;
    public bool CableCompleted => cableCompleted;
    public bool AllCompleted => allCompleted;

    public void CheckCompleted()
    {
        if (!CableCompleted && AllFilled(cableSlots))
        {
            cableCompleted = true;
            onCableCompleted?.Invoke();
        }

        if (!disksCompleted && AllFilled(DisksSlots))
        {
            disksCompleted = true;
            onDisksCompleted?.Invoke();
        }

        if (!fusesCompleted && AllFilled(fuseSlots))
        {
            fusesCompleted = true;
            onFusesCompleted?.Invoke();
        }

        if (allCompleted)
            return;

        bool hasCable = HasSlots(cableSlots);
        bool hasDisks = HasSlots(DisksSlots);
        bool hasFuses = HasSlots(fuseSlots);

        if (!hasCable && !hasDisks && !hasFuses)
            return;

        bool cableDone = !hasCable || cableCompleted;
        bool disksDone = !hasDisks || disksCompleted;
        bool fusesDone = !hasFuses || fusesCompleted;

        if (cableDone && disksDone && fusesDone)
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
