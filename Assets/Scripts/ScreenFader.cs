using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Fade to black, load scene, fade back in.
/// No scene setup needed: builds its own overlay on first use and persists across scenes.
/// Usage: ScreenFader.Instance.FadeAndLoad("SceneName");
/// </summary>
public class ScreenFader : MonoBehaviour
{
    private static ScreenFader _instance;

    public static ScreenFader Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("ScreenFader");
                _instance = go.AddComponent<ScreenFader>();
            }
            return _instance;
        }
    }

    // Default speeds (seconds). Raise for slower fades.
    public const float DefaultFadeOutDuration = 2.5f;
    public const float DefaultFadeInDuration = 2f;

    private CanvasGroup _group;
    private bool _busy;

    public bool IsBusy => _busy;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
        BuildOverlay();
    }

    private void BuildOverlay()
    {
        GameObject canvasGO = new GameObject("FadeCanvas");
        canvasGO.transform.SetParent(transform, false);

        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        _group = canvasGO.AddComponent<CanvasGroup>();
        _group.alpha = 0f;
        _group.blocksRaycasts = false;
        _group.interactable = false;

        GameObject imageGO = new GameObject("Black");
        imageGO.transform.SetParent(canvasGO.transform, false);

        Image image = imageGO.AddComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = true;

        RectTransform rt = image.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // Pass a negative value to use the default.
    public void FadeAndLoad(string sceneName, float fadeOutDuration = -1f, float fadeInDuration = -1f)
    {
        if (_busy)
            return;

        if (fadeOutDuration < 0f) fadeOutDuration = DefaultFadeOutDuration;
        if (fadeInDuration < 0f) fadeInDuration = DefaultFadeInDuration;

        StartCoroutine(FadeAndLoadRoutine(sceneName, fadeOutDuration, fadeInDuration));
    }

    private IEnumerator FadeAndLoadRoutine(string sceneName, float fadeOutDuration, float fadeInDuration)
    {
        _busy = true;
        _group.blocksRaycasts = true;

        yield return Fade(_group.alpha, 1f, fadeOutDuration);

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        while (op != null && !op.isDone)
            yield return null;

        yield return Fade(1f, 0f, fadeInDuration);

        _group.blocksRaycasts = false;
        _busy = false;
    }

    // Instantly black. Use at scene start, then call FadeInNow().
    public void SetBlack()
    {
        _group.alpha = 1f;
        _group.blocksRaycasts = true;
    }

    // Fades from black to clear, no scene change.
    public void FadeInNow(float duration = -1f)
    {
        if (_busy)
            return;

        if (duration < 0f) duration = DefaultFadeInDuration;
        StartCoroutine(FadeInRoutine(duration));
    }

    private IEnumerator FadeInRoutine(float duration)
    {
        _busy = true;
        yield return Fade(_group.alpha, 0f, duration);
        _group.blocksRaycasts = false;
        _busy = false;
    }

    // Fades to black, then quits (stops Play Mode in the editor).
    public void FadeOutAndQuit(float duration = -1f)
    {
        if (_busy)
            return;

        if (duration < 0f) duration = DefaultFadeOutDuration;
        StartCoroutine(QuitRoutine(duration));
    }

    private IEnumerator QuitRoutine(float duration)
    {
        _busy = true;
        _group.blocksRaycasts = true;
        yield return Fade(_group.alpha, 1f, duration);

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Used by LoadingScreen: fade out, activate the already-loaded scene, fade in.
    // Runs here (not on the loading scene) because the loading scene is destroyed on activation.
    public void FinishLoad(AsyncOperation op, float fadeOutDuration = -1f, float fadeInDuration = -1f)
    {
        if (fadeOutDuration < 0f) fadeOutDuration = DefaultFadeOutDuration;
        if (fadeInDuration < 0f) fadeInDuration = DefaultFadeInDuration;

        StartCoroutine(FinishLoadRoutine(op, fadeOutDuration, fadeInDuration));
    }

    private IEnumerator FinishLoadRoutine(AsyncOperation op, float fadeOutDuration, float fadeInDuration)
    {
        _busy = true;
        _group.blocksRaycasts = true;

        yield return Fade(_group.alpha, 1f, fadeOutDuration);

        op.allowSceneActivation = true;
        while (!op.isDone)
            yield return null;

        yield return Fade(1f, 0f, fadeInDuration);

        _group.blocksRaycasts = false;
        _busy = false;
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            _group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        _group.alpha = to;
    }
}