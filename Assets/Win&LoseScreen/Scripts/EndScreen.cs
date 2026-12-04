using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Put on any object in the Win/Lose scene.
/// - Plays looping background music when the scene starts.
/// - Play Again / Main Menu buttons (hook OnClick to Retry() and MainMenu()).
/// - Hotkeys: R = play again, Esc = main menu.
/// - Optional: shows time remaining from the game.
/// </summary>
public class EndScreen : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string _gameSceneName = "GameScene";
    [SerializeField] private string _menuSceneName = "MainMenu";
    [Tooltip("Play Again goes through the loading screen scene.")]
    [SerializeField] private bool _useLoadingScreen = true;
    [SerializeField] private string _loadingSceneName = "LoadingScreen";

    [Header("Fade")]
    [SerializeField] private float _fadeOutDuration = 1.5f;
    [SerializeField] private float _fadeInDuration = 1.5f;

    [Header("Background Music")]
    [SerializeField] private AudioClip _backgroundMusic;
    [Range(0f, 1f)][SerializeField] private float _musicVolume = 0.6f;

    [Header("Hotkeys")]
    [Tooltip("R = play again, Esc = main menu.")]
    [SerializeField] private bool _enableHotkeys = true;

    [Header("Time Remaining (optional)")]
    [SerializeField] private TMP_Text _timeRemainingText;
    [SerializeField] private string _timePrefix = "TIME REMAINING: ";

    private AudioSource _musicSource;

    private void Awake()
    {
        // Player controller usually locks the cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        ShowTimeRemaining();
    }

    private void Start()
    {
        PlayMusic();
    }

    private void Update()
    {
        if (!_enableHotkeys)
            return;

        bool rPressed;
        bool escPressed;

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        rPressed = keyboard.rKey.wasPressedThisFrame;
        escPressed = keyboard.escapeKey.wasPressedThisFrame;
#else
        rPressed = Input.GetKeyDown(KeyCode.R);
        escPressed = Input.GetKeyDown(KeyCode.Escape);
#endif

        if (rPressed)
            Retry();
        else if (escPressed)
            MainMenu();
    }

    private void PlayMusic()
    {
        if (_backgroundMusic == null)
            return;

        _musicSource = GetComponent<AudioSource>();
        if (_musicSource == null)
            _musicSource = gameObject.AddComponent<AudioSource>();

        _musicSource.clip = _backgroundMusic;
        _musicSource.loop = true;
        _musicSource.playOnAwake = false;
        _musicSource.spatialBlend = 0f; // 2D sound
        _musicSource.volume = _musicVolume;
        _musicSource.Play();
    }

    private void ShowTimeRemaining()
    {
        if (_timeRemainingText == null)
            return;

        if (TimeManager.LastTimeRemaining < 0f)
        {
            _timeRemainingText.text = _timePrefix + "--:--";
            return;
        }

        int minutes = Mathf.FloorToInt(TimeManager.LastTimeRemaining / 60f);
        int seconds = Mathf.FloorToInt(TimeManager.LastTimeRemaining % 60f);
        _timeRemainingText.text = _timePrefix + string.Format("{0:00}:{1:00}", minutes, seconds);
    }

    // Play Again button
    public void Retry()
    {
        if (ScreenFader.Instance.IsBusy)
            return;

        LoadingScreen.TargetScene = _gameSceneName;

        string firstScene = _useLoadingScreen ? _loadingSceneName : _gameSceneName;
        ScreenFader.Instance.FadeAndLoad(firstScene, _fadeOutDuration, _fadeInDuration);
    }

    // Main Menu button
    public void MainMenu()
    {
        if (ScreenFader.Instance.IsBusy)
            return;

        ScreenFader.Instance.FadeAndLoad(_menuSceneName, _fadeOutDuration, _fadeInDuration);
    }

    public void LoadScene(string sceneName)
    {
        if (ScreenFader.Instance.IsBusy)
            return;

        ScreenFader.Instance.FadeAndLoad(sceneName, _fadeOutDuration, _fadeInDuration);
    }

    public void Quit()
    {
        ScreenFader.Instance.FadeOutAndQuit(_fadeOutDuration);
    }
}