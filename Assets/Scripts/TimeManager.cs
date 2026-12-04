using UnityEngine;
using TMPro;

public class TimeManager : MonoBehaviour
{
    [Header("Displays (UI + 3D model text)")]
    [Tooltip("Add every timer text here. Works with both TextMeshProUGUI and 3D TextMeshPro.")]
    [SerializeField] private TMP_Text[] _timerTexts;

    [Header("Time")]
    [Min(0)][SerializeField] private int _minutes = 15;
    [Range(0, 59)][SerializeField] private int _seconds = 0;

    private float _timeRemaining;

    [Header("On Time Up")]
    [SerializeField] private string _loseSceneName = "LoseScreen";
    [SerializeField] private float _fadeDuration = 1.5f;

    private bool _finished;

    public float TimeRemaining => _timeRemaining;

    private void Awake()
    {
        _timeRemaining = _minutes * 60f + _seconds;
    }

    private void Start()
    {
        UpdateTexts();
    }

    private void Update()
    {
        if (_finished)
            return;

        _timeRemaining = Mathf.Max(0f, _timeRemaining - Time.deltaTime);
        UpdateTexts();

        if (_timeRemaining <= 0f)
        {
            _finished = true;
            ScreenFader.Instance.FadeAndLoad(_loseSceneName, _fadeDuration);
        }
    }

    // Call from win trigger to stop the timer without losing
    public void StopTimer()
    {
        _finished = true;
    }

    private void UpdateTexts()
    {
        int minutes = Mathf.FloorToInt(_timeRemaining / 60f);
        int seconds = Mathf.FloorToInt(_timeRemaining % 60f);
        string formatted = string.Format("{0:00}:{1:00}", minutes, seconds);

        foreach (TMP_Text text in _timerTexts)
        {
            if (text != null)
                text.text = formatted;
        }
    }
}