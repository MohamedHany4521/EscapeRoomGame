using UnityEngine;

/// <summary>
/// Call Win() or Lose() from a UnityEvent (final door, keypad onPasswordCorrect, trigger...).
/// Fades to black, loads the end scene, fades back in.
/// Timer running out already calls the lose scene by itself (see TimeManager.cs).
/// </summary>
public class GameEnding : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string winSceneName = "WinScreen";
    [SerializeField] private string loseSceneName = "LoseScreen";

    [Header("Timer (stops it on win so it can't trigger a loss)")]
    [SerializeField] private TimeManager timer;

    [Header("Fade")]
    [SerializeField] private float fadeOutDuration = 2.5f;
    [SerializeField] private float fadeInDuration = 2f;

    private bool ended;

    public void Win()
    {
        if (ended)
            return;

        ended = true;

        if (timer != null)
            timer.StopTimer();

        ScreenFader.Instance.FadeAndLoad(winSceneName, fadeOutDuration, fadeInDuration);
    }

    public void Lose()
    {
        if (ended)
            return;

        ended = true;

        if (timer != null)
            timer.StopTimer();

        ScreenFader.Instance.FadeAndLoad(loseSceneName, fadeOutDuration, fadeInDuration);
    }
}