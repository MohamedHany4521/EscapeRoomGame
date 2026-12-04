using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class LEDSeq : MonoBehaviour
{
    [SerializeField] private LEDButton[] ledButtons;
    [SerializeField] private float sequenceDelay = 0.6f;
    [SerializeField] private float ledOnDuration = 0.4f;
    [SerializeField] private float nextRoundDelay = 1f;
    [SerializeField] private int maxSequenceLength = 6;

    [Header("Random Code")]
    [SerializeField] private int minRandomCode = 0;
    [SerializeField] private int maxRandomCode = 9;
    [SerializeField] private TextMeshProUGUI[] randomCodeDigits = new TextMeshProUGUI[4];

    [Tooltip("Keypad that receives the generated code as its password.")]
    [SerializeField] private DigitalKeypad keypad;

    [Header("Shader Code Screen")]
    [Tooltip("Renderer of the screen, using False Exit/Screens/LED Code Reveal.")]
    [SerializeField] private Renderer codeScreenRenderer;
    [Min(0)]
    [Tooltip("Screen material slot on the Renderer. Usually 0 for a separate screen mesh.")]
    [SerializeField] private int codeScreenMaterialIndex;

    private const int CodeDigitCount = 4;
    private static readonly int ScreenStateID = Shader.PropertyToID("_State");
    private static readonly int ScreenDigitsID = Shader.PropertyToID("_CodeDigits");
    private static readonly int ScreenProgressID = Shader.PropertyToID("_Progress");
    private MaterialPropertyBlock screenProperties;
    private bool screenWarningShown;
    private int screenState;
    private float screenProgress;
    private bool isSolved;

    public bool IsSolved => isSolved;

    // The same digits sent to the screen, keypad and optional TMP labels; preserves leading zeros.
    public string GeneratedCode
    {
        get
        {
            if (randomCode.Length != CodeDigitCount) return string.Empty;
            return string.Concat(randomCode[0], randomCode[1], randomCode[2], randomCode[3]);
        }
    }

    private readonly List<int> sequence = new List<int>();
    private readonly List<int> playerSequence = new List<int>();

    private int[] randomCode = new int[0];
    private int currentRound;
    private bool isPlayingSequence;
    private bool isPlayerTurn;
    private bool isConfigured;

    private void Awake()
    {
        HideCodeText();
        isConfigured = ledButtons != null && ledButtons.Length > 0;

        if (!isConfigured)
        {
            Debug.LogError("LEDSeq: Assign at least one LED button.", this);
            return;
        }

        if (maxSequenceLength < 1 || minRandomCode < 0 || maxRandomCode > 9 || maxRandomCode < minRandomCode)
        {
            Debug.LogError("LEDSeq: Use at least one round and a digit range within 0 through 9.", this);
            isConfigured = false;
        }

        for (int i = 0; i < ledButtons.Length; i++)
        {
            if (ledButtons[i] == null)
            {
                Debug.LogError($"LEDSeq: LED button at array position {i} is not assigned.", this);
                isConfigured = false;
                continue;
            }

            for (int j = 0; j < i; j++)
            {
                if (ledButtons[j] != null &&
                    ledButtons[j].ButtonIndex == ledButtons[i].ButtonIndex)
                {
                    Debug.LogError(
                        $"LEDSeq: Button index {ledButtons[i].ButtonIndex} is assigned more than once.",
                        this);
                    isConfigured = false;
                }
            }
        }

        // Code exists from the start, before the puzzle is solved
        if (isConfigured)
            GenerateCode();
    }

    private void OnEnable()
    {
        LEDButton.OnLEDButtonPressed += OnButtonPressed;
        SetScreen(isSolved ? 4 : 0, isSolved ? 1f : 0f);
    }

    private void OnDisable()
    {
        LEDButton.OnLEDButtonPressed -= OnButtonPressed;
        StopAllCoroutines();
        isPlayingSequence = false;
        isPlayerTurn = false;
        TurnOffAllLEDs();
        if (!isSolved)
        {
            sequence.Clear();
            playerSequence.Clear();
            currentRound = 0;
            SetScreen(0);
        }
    }

    private void Start()
    {
        if (isConfigured)
        {
            if (keypad != null)
                keypad.SetPassword(GeneratedCode);

            Debug.Log("LED sequence game ready. Press E on a button to start.");
        }
    }

    private void StartNewGame()
    {
        sequence.Clear();
        playerSequence.Clear();
        currentRound = 0;
        HideCodeText();
        SetScreen(0);

        Debug.Log("Simon Says game started!");
        StartCoroutine(NextRound());
    }

    private IEnumerator NextRound()
    {
        currentRound++;

        if (currentRound > maxSequenceLength)
        {
            Debug.Log($"You won! All {maxSequenceLength} rounds completed.");
            currentRound = 0;
            ShowRandomCode();
            yield break;
        }

        int randomLEDIndex = Random.Range(0, ledButtons.Length);
        sequence.Add(randomLEDIndex);

        Debug.Log($"Round {currentRound}: Added LED {randomLEDIndex}.");
        yield return PlaySequenceAndWaitForPlayer();
    }

    private IEnumerator PlaySequenceAndWaitForPlayer()
    {
        while (true)
        {
            yield return PlaySequence();

            playerSequence.Clear();
            isPlayerTurn = true;
            SetScreen(2);

            Debug.Log($"Your turn! Repeat {sequence.Count} LED(s).");

            while (playerSequence.Count < sequence.Count && isPlayerTurn)
                yield return new WaitForSeconds(0.1f);

            isPlayerTurn = false;

            if (IsPlayerSequenceCorrect())
            {
                yield return new WaitForSeconds(nextRoundDelay);
                yield return NextRound();
                yield break;
            }

            SetScreen(3);
            yield return new WaitForSeconds(nextRoundDelay);
        }
    }

    private bool IsPlayerSequenceCorrect()
    {
        if (playerSequence.Count != sequence.Count)
            return false;

        for (int i = 0; i < sequence.Count; i++)
        {
            if (playerSequence[i] != sequence[i])
                return false;
        }

        return true;
    }

    private IEnumerator PlaySequence()
    {
        isPlayingSequence = true;
        isPlayerTurn = false;
        SetScreen(1);

        yield return new WaitForSeconds(sequenceDelay);

        for (int i = 0; i < sequence.Count; i++)
        {
            yield return PlayLED(sequence[i]);
            SetScreen(1, (i + 1f) / sequence.Count);
            yield return new WaitForSeconds(sequenceDelay);
        }

        isPlayingSequence = false;
    }

    private IEnumerator PlayLED(int ledIndex)
    {
        if (ledIndex < 0 || ledIndex >= ledButtons.Length || ledButtons[ledIndex] == null)
            yield break;

        ledButtons[ledIndex].TurnOn();
        yield return new WaitForSeconds(ledOnDuration);
        ledButtons[ledIndex].TurnOff();
    }

    private void OnButtonPressed(int buttonIndex)
    {
        if (!isConfigured || isSolved)
            return;

        int ledArrayIndex = FindLEDArrayIndex(buttonIndex);

        if (ledArrayIndex < 0)
        {
            Debug.LogWarning($"LEDSeq: No LED button has button index {buttonIndex}.", this);
            return;
        }

        if (currentRound == 0)
        {
            Debug.Log($"Starting game with button {buttonIndex}.");
            StartNewGame();
            return;
        }

        if (!isPlayerTurn ||
            isPlayingSequence ||
            playerSequence.Count >= sequence.Count)
        {
            return;
        }

        playerSequence.Add(ledArrayIndex);
        SetScreen(2, playerSequence.Count / (float)sequence.Count);
    }

    private int FindLEDArrayIndex(int buttonIndex)
    {
        for (int i = 0; i < ledButtons.Length; i++)
        {
            if (ledButtons[i].ButtonIndex == buttonIndex)
                return i;
        }

        return -1;
    }

    // Generates the code once, up front. Does not reveal it.
    private void GenerateCode()
    {
        randomCode = new int[CodeDigitCount];

        for (int i = 0; i < CodeDigitCount; i++)
            randomCode[i] = Random.Range(minRandomCode, maxRandomCode + 1);
    }

    // Reveals the already-generated code once the puzzle is solved.
    private void ShowRandomCode()
    {
        if (randomCode.Length != CodeDigitCount)
            return;

        for (int i = 0; i < CodeDigitCount; i++)
        {
            // Old TMP fields still work, but are no longer required for code generation.
            if (randomCodeDigits != null && i < randomCodeDigits.Length && randomCodeDigits[i] != null)
            {
                randomCodeDigits[i].text = randomCode[i].ToString();
                randomCodeDigits[i].gameObject.SetActive(true);
            }
        }

        isSolved = true;
        SetScreen(4, 1f);
    }

    // Optional: wire a room-reset button to this method. Waits for the next LED press.
    // Keeps the same code so the keypad password stays valid.
    [ContextMenu("Reset Puzzle (Play Mode)")]
    public void ResetPuzzle()
    {
        if (!Application.isPlaying) return;
        StopAllCoroutines();
        isSolved = false;
        isPlayingSequence = false;
        isPlayerTurn = false;
        currentRound = 0;
        sequence.Clear();
        playerSequence.Clear();
        TurnOffAllLEDs();
        HideCodeText();
        SetScreen(0);
    }

    private void HideCodeText()
    {
        if (randomCodeDigits == null) return;
        foreach (TextMeshProUGUI text in randomCodeDigits)
            if (text != null) text.gameObject.SetActive(false);
    }

    private void TurnOffAllLEDs()
    {
        if (ledButtons == null) return;
        foreach (LEDButton button in ledButtons)
            if (button != null) button.TurnOff();
    }

    // States: 0 locked, 1 watch, 2 repeat, 3 wrong, 4 solved.
    private void SetScreen(int state, float progress = 0f)
    {
        screenState = state;
        screenProgress = Mathf.Clamp01(progress);
        RefreshCodeScreen();
    }

    [ContextMenu("Refresh Code Screen")]
    public void RefreshCodeScreen()
    {
        if (!Application.isPlaying || codeScreenRenderer == null) return;
        Material[] materials = codeScreenRenderer.sharedMaterials;
        if (codeScreenMaterialIndex < 0 || codeScreenMaterialIndex >= materials.Length ||
            materials[codeScreenMaterialIndex] == null ||
            !materials[codeScreenMaterialIndex].HasProperty(ScreenStateID) ||
            !materials[codeScreenMaterialIndex].HasProperty(ScreenDigitsID) ||
            !materials[codeScreenMaterialIndex].HasProperty(ScreenProgressID))
        {
            if (!screenWarningShown)
            {
                Debug.LogError("LEDSeq: Assign the LED Code Reveal material to the chosen screen material slot.", this);
                screenWarningShown = true;
            }
            return;
        }
        screenWarningShown = false;
        if (screenProperties == null) screenProperties = new MaterialPropertyBlock();
        codeScreenRenderer.GetPropertyBlock(screenProperties, codeScreenMaterialIndex);
        screenProperties.SetFloat(ScreenStateID, screenState);
        screenProperties.SetFloat(ScreenProgressID, screenProgress);
        Vector4 digits = Vector4.zero;
        if (isSolved && randomCode.Length == CodeDigitCount)
            digits = new Vector4(randomCode[0], randomCode[1], randomCode[2], randomCode[3]);
        screenProperties.SetVector(ScreenDigitsID, digits);
        codeScreenRenderer.SetPropertyBlock(screenProperties, codeScreenMaterialIndex);
    }
}