using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Put on an object in the Loading Screen scene.
/// Loads the target level in the background, shows progress, then fades out,
/// switches to the level and fades in.
/// </summary>
public class LoadingScreen : MonoBehaviour
{
    // Set by MainMenu before loading this scene
    public static string TargetScene = string.Empty;

    [Header("Fallback")]
    [Tooltip("Used if this scene is opened directly (no MainMenu).")]
    [SerializeField] private string defaultLevelName = "Level1";

    [Header("Progress UI (optional)")]
    [SerializeField] private Slider progressBar;
    [SerializeField] private TMP_Text progressText;

    [Header("Timing")]
    [Tooltip("Shows the loading screen at least this long, even if loading is instant.")]
    [SerializeField] private float minimumDisplayTime = 3f;
    [Tooltip("How fast the bar fills (per second).")]
    [SerializeField] private float barSpeed = 0.5f;
    [SerializeField] private float fadeOutDuration = 1.5f;
    [SerializeField] private float fadeInDuration = 1.5f;

    private float displayedProgress;

    private IEnumerator Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetProgress(0f);

        bool usingFallback = string.IsNullOrEmpty(TargetScene);
        string target = usingFallback ? defaultLevelName : TargetScene;
        TargetScene = string.Empty;

        if (usingFallback)
            Debug.LogWarning($"LoadingScreen: no target from MainMenu, using Default Level Name '{target}'.", this);
        else
            Debug.Log($"LoadingScreen: loading '{target}'.", this);

        // Let this scene finish fading in first
        while (ScreenFader.Instance.IsBusy)
            yield return null;

        AsyncOperation op = SceneManager.LoadSceneAsync(target);
        if (op == null)
        {
            Debug.LogError($"LoadingScreen: scene '{target}' not found. Add it to Build Settings.", this);
            yield break;
        }

        op.allowSceneActivation = false;

        float elapsed = 0f;
        while (op.progress < 0.9f || elapsed < minimumDisplayTime || displayedProgress < 1f)
        {
            elapsed += Time.unscaledDeltaTime;

            float realProgress = Mathf.Clamp01(op.progress / 0.9f);
            float timeProgress = Mathf.Clamp01(elapsed / Mathf.Max(minimumDisplayTime, 0.01f));
            float goal = Mathf.Min(realProgress, timeProgress);

            displayedProgress = Mathf.MoveTowards(displayedProgress, goal, barSpeed * Time.unscaledDeltaTime);
            SetProgress(displayedProgress);
            yield return null;
        }

        SetProgress(1f);
        ScreenFader.Instance.FinishLoad(op, fadeOutDuration, fadeInDuration);
    }

    private void SetProgress(float value)
    {
        if (progressBar != null)
            progressBar.value = value;

        if (progressText != null)
            progressText.text = Mathf.RoundToInt(value * 100f) + "%";
    }
}