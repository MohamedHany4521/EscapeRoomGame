using UnityEngine;
using UnityEngine.Events;

public class MissingObjectPuzzle : MonoBehaviour
{
    [SerializeField] private MissingPartSlot[] slots;
    [SerializeField] private UnityEvent onPuzzleCompleted;

    private bool completed;

    public void CheckCompleted()
    {
        if (completed)
            return;

        foreach (MissingPartSlot slot in slots)
        {
            if (!slot.IsFilled)
                return;
        }

        completed = true;
        onPuzzleCompleted?.Invoke();
    }
}