using UnityEngine;

/// <summary>
/// Main menu buttons. Hook Start button OnClick to StartGame(), Quit button to QuitGame().
/// Start: fade out -> Loading Screen scene -> (LoadingScreen loads the level) -> fade in.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string levelSceneName = "Level1";
    [SerializeField] private string loadingSceneName = "LoadingScreen";
    [Tooltip("If false, goes straight to the level without the loading screen.")]
    [SerializeField] private bool useLoadingScreen = true;

    [Header("Fade")]
    [SerializeField] private float fadeOutDuration = 1.5f;
    [SerializeField] private float fadeInDuration = 1.5f;
    [Tooltip("Fade in from black when the menu opens.")]
    [SerializeField] private bool fadeInOnStart = true;

    private bool needsFadeIn;

    private void Awake()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        // If the fader is already mid-fade (coming back from another scene), leave it alone
        if (fadeInOnStart && !ScreenFader.Instance.IsBusy)
        {
            ScreenFader.Instance.SetBlack();
            needsFadeIn = true;
        }
    }

    private void Start()
    {
        if (needsFadeIn)
            ScreenFader.Instance.FadeInNow(fadeInDuration);
    }

    public void StartGame()
    {
        if (ScreenFader.Instance.IsBusy)
            return;

        LoadingScreen.TargetScene = levelSceneName;

        string firstScene = useLoadingScreen ? loadingSceneName : levelSceneName;
        ScreenFader.Instance.FadeAndLoad(firstScene, fadeOutDuration, fadeInDuration);
    }

    public void QuitGame()
    {
        ScreenFader.Instance.FadeOutAndQuit(fadeOutDuration);
    }
}
