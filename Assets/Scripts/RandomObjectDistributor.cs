using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Shuffles a list of objects (keys, fuses, disks, cable...) across a list of sockets
/// (empty transforms inside drawers, hidden areas...) so the layout differs every run.
/// Each socket holds at most one object.
/// </summary>
public class RandomObjectDistributor : MonoBehaviour
{
    [Header("Objects")]
    [Tooltip("Scene objects are moved to a socket. Prefab assets are instantiated at a socket.")]
    [SerializeField] private List<GameObject> objects = new List<GameObject>();

    [Header("Sockets (drawers, hidden areas)")]
    [Tooltip("Empty transforms marking where an object can be placed. Put them inside drawers / hidden spots.")]
    [SerializeField] private List<Transform> sockets = new List<Transform>();

    [Header("Placement")]
    [Tooltip("Parent the object to its socket so it moves with the drawer.")]
    [SerializeField] private bool parentToSocket = true;
    [SerializeField] private bool matchSocketRotation = true;

    [Header("Timing")]
    [SerializeField] private bool randomizeOnAwake = true;

    [Header("Debug")]
    [Tooltip("Same layout every run (for testing).")]
    [SerializeField] private bool useFixedSeed = false;
    [SerializeField] private int seed = 12345;
    [SerializeField] private bool logPlacements = true;

    [Header("Events")]
    [SerializeField] private UnityEvent onRandomized;

    private readonly List<GameObject> spawnedInstances = new List<GameObject>();

    private void Awake()
    {
        if (randomizeOnAwake)
            Randomize();
    }

    // Can also be called from a UnityEvent (e.g. a reset button).
    public void Randomize()
    {
        // Remove copies made by a previous Randomize() so prefabs don't pile up
        foreach (GameObject instance in spawnedInstances)
        {
            if (instance != null)
                Destroy(instance);
        }
        spawnedInstances.Clear();

        List<GameObject> items = new List<GameObject>();
        foreach (GameObject obj in objects)
        {
            if (obj != null)
                items.Add(obj);
        }

        List<Transform> freeSockets = new List<Transform>();
        foreach (Transform socket in sockets)
        {
            if (socket != null)
                freeSockets.Add(socket);
        }

        if (items.Count == 0 || freeSockets.Count == 0)
        {
            Debug.LogWarning("RandomObjectDistributor: needs at least one object and one socket.", this);
            return;
        }

        if (items.Count > freeSockets.Count)
        {
            Debug.LogWarning(
                $"RandomObjectDistributor: {items.Count} objects but only {freeSockets.Count} sockets. " +
                $"{items.Count - freeSockets.Count} object(s) will not be placed. Add more sockets.", this);
        }

        System.Random rng = useFixedSeed ? new System.Random(seed) : new System.Random();
        Shuffle(freeSockets, rng);

        int count = Mathf.Min(items.Count, freeSockets.Count);
        for (int i = 0; i < count; i++)
            Place(items[i], freeSockets[i]);

        onRandomized?.Invoke();
    }

    private void Place(GameObject item, Transform socket)
    {
        // Prefab assets have no valid scene, scene objects do
        bool isSceneObject = item.scene.IsValid();
        GameObject instance = isSceneObject ? item : Instantiate(item);

        if (!isSceneObject)
            spawnedInstances.Add(instance);

        Transform t = instance.transform;

        if (parentToSocket)
            t.SetParent(socket, true);

        t.position = socket.position;

        if (matchSocketRotation)
            t.rotation = socket.rotation;

        if (logPlacements)
            Debug.Log($"RandomObjectDistributor: '{instance.name}' -> '{socket.name}'", socket);
    }

    // Fisher-Yates shuffle
    private static void Shuffle<T>(List<T> list, System.Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (sockets == null)
            return;

        Gizmos.color = Color.yellow;
        foreach (Transform socket in sockets)
        {
            if (socket != null)
                Gizmos.DrawWireSphere(socket.position, 0.08f);
        }
    }
}
