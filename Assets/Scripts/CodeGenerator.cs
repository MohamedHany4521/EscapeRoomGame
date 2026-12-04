using TMPro;
using UnityEngine;

/// <summary>
/// Generates a random 4-digit code at startup and sets it as the password
/// of the assigned DigitalKeypad(s). Optionally writes the digits to text objects
/// (clues, notes, screens) so the player can find the code.
/// </summary>
public class CodeGenerator : MonoBehaviour
{
    private const int DigitCount = 4;

    [Header("Keypads (padlocks)")]
    [Tooltip("Every keypad here gets the generated code as its password.")]
    [SerializeField] private DigitalKeypad[] keypads;

    [Header("Digit Range")]
    [Range(0, 9)][SerializeField] private int minDigit = 0;
    [Range(0, 9)][SerializeField] private int maxDigit = 9;
    [Tooltip("If true, no digit repeats (needs a range of at least 4 digits).")]
    [SerializeField] private bool uniqueDigits = false;

    [Header("Optional Display")]
    [Tooltip("One text per digit (4 items). Works with UI and 3D TextMeshPro.")]
    [SerializeField] private TMP_Text[] digitTexts = new TMP_Text[DigitCount];

    [Tooltip("Optional. Shows the full code in one text, e.g. 5 5 6 7 or 5567.")]
    [SerializeField] private TMP_Text fullCodeText;

    [Tooltip("Hide the digit texts until ShowCode() is called (e.g. after a puzzle).")]
    [SerializeField] private bool hideDisplayAtStart = false;

    [Header("Debug")]
    [SerializeField] private bool logCodeInConsole = true;

    private readonly int[] digits = new int[DigitCount];
    private bool generated;

    // Full code as text, leading zeros preserved (e.g. "0427")
    public string Code { get; private set; } = string.Empty;

    public int GetDigit(int index)
    {
        return index >= 0 && index < DigitCount ? digits[index] : -1;
    }

    private void Awake()
    {
        Generate();
    }

    // Creates a new code and sends it to all keypads.
    public void Generate()
    {
        int min = Mathf.Min(minDigit, maxDigit);
        int max = Mathf.Max(minDigit, maxDigit);

        bool canBeUnique = uniqueDigits && (max - min + 1) >= DigitCount;
        if (uniqueDigits && !canBeUnique)
            Debug.LogWarning("CodeGenerator: range too small for unique digits. Allowing repeats.", this);

        for (int i = 0; i < DigitCount; i++)
        {
            int value;
            do
            {
                value = Random.Range(min, max + 1);
            }
            while (canBeUnique && UsedBefore(value, i));

            digits[i] = value;
        }

        Code = string.Concat(digits[0], digits[1], digits[2], digits[3]);
        generated = true;

        SendToKeypads();
        UpdateDisplay();
        SetDisplayVisible(!hideDisplayAtStart);

        if (logCodeInConsole)
            Debug.Log($"CodeGenerator: code is {Code}", this);
    }

    // Show the code on the assigned texts (call from a puzzle-solved event).
    public void ShowCode()
    {
        if (!generated)
            Generate();

        SetDisplayVisible(true);
    }

    public void HideCode()
    {
        SetDisplayVisible(false);
    }

    private bool UsedBefore(int value, int upToIndex)
    {
        for (int i = 0; i < upToIndex; i++)
        {
            if (digits[i] == value)
                return true;
        }

        return false;
    }

    private void SendToKeypads()
    {
        if (keypads == null)
            return;

        foreach (DigitalKeypad keypad in keypads)
        {
            if (keypad != null)
                keypad.SetPassword(Code);
        }
    }

    private void UpdateDisplay()
    {
        if (digitTexts != null)
        {
            for (int i = 0; i < digitTexts.Length && i < DigitCount; i++)
            {
                if (digitTexts[i] != null)
                    digitTexts[i].text = digits[i].ToString();
            }
        }

        if (fullCodeText != null)
            fullCodeText.text = Code;
    }

    private void SetDisplayVisible(bool visible)
    {
        if (digitTexts != null)
        {
            foreach (TMP_Text text in digitTexts)
            {
                if (text != null)
                    text.gameObject.SetActive(visible);
            }
        }

        if (fullCodeText != null)
            fullCodeText.gameObject.SetActive(visible);
    }
}