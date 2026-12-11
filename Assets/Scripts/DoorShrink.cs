using System.Collections;
using UnityEngine;

public class DoorShrink : MonoBehaviour
{
    [Tooltip("Object to scale. Uses this object if empty.")]
    [SerializeField] private Transform door;
    [SerializeField] private float fromZ = 1f;
    [SerializeField] private float toZ = 0.5f;
    [SerializeField, Min(0.01f)] private float duration = 0.5f;

    private bool running;

    // Call from a UnityEvent or script
    public void ShrinkDoor()
    {
        if (running)
            return;

        if (door == null)
            door = transform;

        StartCoroutine(ShrinkRoutine());
    }

    private IEnumerator ShrinkRoutine()
    {
        running = true;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            SetScaleZ(Mathf.Lerp(fromZ, toZ, elapsed / duration));
            yield return null;
        }

        SetScaleZ(toZ);
        running = false;
    }

    private void SetScaleZ(float z)
    {
        Vector3 scale = door.localScale;
        scale.z = z;
        door.localScale = scale;
    }
}
