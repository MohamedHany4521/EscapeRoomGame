using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

// SETUP
// 1. Add this component to ONE active GameObject in the scene.
// 2. Add an Objectives entry for each row on your board.
// 3. Give every entry a unique ID, enter its text, and assign its TMP label.
// 4. Call these from your puzzle scripts (Start or later):
//    ObjectiveManager.Instance.CompleteObjective("restore_power");
//    ObjectiveManager.Instance.SetObjectiveText("find_fuses", "Find fuses: 1 / 3");
//    ObjectiveManager.Instance.ResetAllObjectives();
// This manages text/completion only. It does not reset puzzles or save progress.

[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public class ObjectiveManager : MonoBehaviour
{
    public static ObjectiveManager Instance { get; private set; }

    [Serializable]
    public class Objective
    {
        [Tooltip("Unique, case-sensitive ID used by other scripts. Example: restore_power")]
        public string id;

        [TextArea(1, 3)]
        public string text;

        [Tooltip("Assign this row's TextMeshPro UI or 3D text component.")]
        public TMP_Text label;

        [NonSerialized] public bool completed;
    }

    [Header("Objectives - one entry per text row")]
    [SerializeField] private List<Objective> objectives = new List<Objective>();

    [Header("Appearance")]
    [SerializeField] private Color activeColor = new Color(0.5f, 0.9f, 1f, 1f);
    [SerializeField] private Color completedColor = new Color(0.4f, 1f, 0.55f, 1f);
    [SerializeField] private bool strikeThroughCompleted = true;

    [Header("Optional Event")]
    [Tooltip("Fires when the last unfinished objective is completed. Repeated completion calls do not fire it again. Resetting an objective allows it to fire again.")]
    [SerializeField] private UnityEvent onAllObjectivesCompleted = new UnityEvent();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Only one ObjectiveManager is allowed in the loaded scene(s). Removing the extra component.", this);
            Destroy(this);
            return;
        }

        Instance = this;

        foreach (Objective objective in objectives)
        {
            if (objective != null && objective.label == null)
                Debug.LogWarning("Assign a TMP label for objective: " + objective.id, this);
        }

        ResetAllObjectives();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // Can also be selected in a Button OnClick or another UnityEvent.
    public void CompleteObjective(string id)
    {
        Objective objective = FindObjective(id);
        if (objective == null || objective.completed)
            return;

        objective.completed = true;
        RefreshObjective(objective);

        if (AreAllObjectivesComplete())
            onAllObjectivesCompleted?.Invoke();
    }

    // Changes the displayed text without changing completion status.
    public void SetObjectiveText(string id, string newText)
    {
        Objective objective = FindObjective(id);
        if (objective == null)
            return;

        objective.text = newText ?? string.Empty;
        RefreshObjective(objective);
    }

    public bool IsObjectiveComplete(string id)
    {
        Objective objective = FindObjective(id);
        return objective != null && objective.completed;
    }

    // Marks one objective unfinished. Keeps its current text.
    public void ResetObjective(string id)
    {
        Objective objective = FindObjective(id);
        if (objective == null)
            return;

        objective.completed = false;
        RefreshObjective(objective);
    }

    // Call as part of your room-restart logic. Keeps the current objective texts.
    [ContextMenu("Reset All Objectives")]
    public void ResetAllObjectives()
    {
        foreach (Objective objective in objectives)
        {
            if (objective == null)
                continue;

            objective.completed = false;
            RefreshObjective(objective);
        }
    }

    public bool AreAllObjectivesComplete()
    {
        if (objectives.Count == 0)
            return false;

        foreach (Objective objective in objectives)
        {
            if (objective == null || !objective.completed)
                return false;
        }

        return true;
    }

    [ContextMenu("Refresh Objective Texts")]
    public void RefreshAllObjectives()
    {
        foreach (Objective objective in objectives)
            RefreshObjective(objective);
    }

    private void RefreshObjective(Objective objective)
    {
        if (objective == null || objective.label == null)
            return;

        objective.label.text = objective.text ?? string.Empty;
        objective.label.color = objective.completed ? completedColor : activeColor;

        // Toggle only strikethrough; keep existing bold/italic and other styles.
        if (objective.completed && strikeThroughCompleted)
            objective.label.fontStyle |= FontStyles.Strikethrough;
        else
            objective.label.fontStyle &= ~FontStyles.Strikethrough;
    }

    private Objective FindObjective(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            Debug.LogWarning("Objective ID cannot be empty.", this);
            return null;
        }

        Objective found = null;
        foreach (Objective objective in objectives)
        {
            if (objective == null || objective.id != id)
                continue;

            if (found != null)
            {
                Debug.LogError("Duplicate objective ID: " + id + ". Give every objective a unique ID.", this);
                return null;
            }

            found = objective;
        }

        if (found == null)
            Debug.LogWarning("Objective ID not found: " + id + ". Check the spelling and capitalization.", this);

        return found;
    }
}
