using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// In-game pause menu. Esc opens/closes it, freezes the game and shows the cursor.
/// Put this on an object that stays ACTIVE (e.g. the Canvas or a manager), not on the panel itself.
/// Buttons: Return -> Resume(), Main Menu -> MainMenu(), Quit Game -> QuitGame().
/// </summary>
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [Header("UI")]
    [Tooltip("The menu panel that holds the buttons. Hidden until paused.")]
    [SerializeField] private GameObject pausePanel;
    [Tooltip("Optional sub panels for the Options / Credits buttons.")]
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private GameObject creditsPanel;

    [Header("Input")]
    [SerializeField] private KeyCode pauseKey = KeyCode.Escape;

    [Header("Freeze Player")]
    [Tooltip("Drag player movement / mouse look / interaction scripts here. They are disabled while paused.")]
    [SerializeField] private MonoBehaviour[] disableWhilePaused;

    [Header("Scenes")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private float fadeOutDuration = 1.5f;
    [SerializeField] private float fadeInDuration = 1.5f;

    private readonly List<MonoBehaviour> disabledByPause = new List<MonoBehaviour>();
    private bool puzzleBusyLastFrame;

    private void Awake()
    {
        IsPaused = false;
        SetPanelsVisible(false);
    }

    private void Update()
    {
        // Esc also exits puzzles. Ignore it while a puzzle is focused or just closed.
        PuzzleFocusController puzzle = PuzzleFocusController.Instance;
        bool puzzleBusy = puzzle != null && (puzzle.IsFocused || puzzle.IsTransitioning);
        bool ignore = puzzleBusy || puzzleBusyLastFrame;
        puzzleBusyLastFrame = puzzleBusy;

        if (ignore)
            return;

        if (Input.GetKeyDown(pauseKey))
        {
            if (IsPaused)
                Resume();
            else
                Pause();
        }
    }

    public void Pause()
    {
        if (IsPaused || ScreenFader.Instance.IsBusy)
            return;

        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;

        disabledByPause.Clear();
        foreach (MonoBehaviour script in disableWhilePaused)
        {
            if (script != null && script.enabled)
            {
                script.enabled = false;
                disabledByPause.Add(script);
            }
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SetPanelsVisible(true);
    }

    // Return button
    public void Resume()
    {
        if (!IsPaused)
            return;

        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        foreach (MonoBehaviour script in disabledByPause)
        {
            if (script != null)
                script.enabled = true;
        }
        disabledByPause.Clear();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        SetPanelsVisible(false);
    }

    // Main Menu button
    public void MainMenu()
    {
        if (ScreenFader.Instance.IsBusy)
            return;

        ReleasePause();
        ScreenFader.Instance.FadeAndLoad(mainMenuSceneName, fadeOutDuration, fadeInDuration);
    }

    // Quit Game button
    public void QuitGame()
    {
        if (ScreenFader.Instance.IsBusy)
            return;

        ReleasePause();
        ScreenFader.Instance.FadeOutAndQuit(fadeOutDuration);
    }

    // Options button
    public void OpenOptions()
    {
        ShowSubPanel(optionsPanel);
    }

    // Credits button
    public void OpenCredits()
    {
        ShowSubPanel(creditsPanel);
    }

    // Back button inside Options / Credits
    public void CloseSubPanels()
    {
        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(IsPaused);
    }

    private void ShowSubPanel(GameObject panel)
    {
        if (panel == null)
            return;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(false);
        panel.SetActive(true);
    }

    // Restore time and audio before leaving the scene, without re-locking the cursor
    private void ReleasePause()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SetPanelsVisible(false);
    }

    private void SetPanelsVisible(bool visible)
    {
        if (pausePanel != null) pausePanel.SetActive(visible);
        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(false);
    }

    private void OnDisable()
    {
        // Never leave the game frozen if this object is disabled or the scene changes
        if (IsPaused)
        {
            IsPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
    }
}
