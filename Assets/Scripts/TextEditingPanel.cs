using UnityEngine;
using TMPro;

public class TextEditingPanel : MonoBehaviour
{
    [Header("Target Display")]
    public TMP_Text targetSentenceText;

    [Header("Error Sentence Display")]
    public TMP_Text errorSentenceText;

    [Header("User Input")]
    public TMP_InputField errorInputField;

    [Header("Voice Status")]
    public TMP_Text voiceStatusText;

    [Header("Feedback")]
    public TMP_Text feedbackText;

    [Header("Content")]
    [TextArea]
    public string targetSentence =
        "The quick brown fox jumps over the lazy dog.";
    [TextArea]
    public string errorSentence =
        "The quik brown fox jump over the lazy dog.";

    void Start()
    {
        targetSentenceText.text = "Target: " + targetSentence;
        errorSentenceText.text = "Error: " + errorSentence;
        errorInputField.text = errorSentence;
        voiceStatusText.text = "";
        feedbackText.text = "";
    }

    public void InsertVoiceText(string recognizedText)
    {
        errorInputField.text += recognizedText + " ";
        voiceStatusText.text = "Voice: " + recognizedText;
    }

    public void OnSubmitCorrection()
    {
        string userInput = errorInputField.text.Trim();
        string target = targetSentence.Trim();

        if (string.Compare(userInput, target,
            System.StringComparison.OrdinalIgnoreCase) == 0)
        {
            feedbackText.text = "✅ Correct!";
            feedbackText.color = Color.green;
        }
        else
        {
            // 找出哪些单词不对
            string[] userWords = userInput.Split(' ');
            string[] targetWords = target.Split(' ');
            int wrongCount = 0;

            for (int i = 0; i < Mathf.Max(userWords.Length, targetWords.Length); i++)
            {
                string uw = i < userWords.Length ? userWords[i] : "";
                string tw = i < targetWords.Length ? targetWords[i] : "";
                if (string.Compare(uw, tw,
                    System.StringComparison.OrdinalIgnoreCase) != 0)
                    wrongCount++;
            }

            feedbackText.text = $"❌ {wrongCount} word(s) incorrect. Try again!";
            feedbackText.color = Color.red;
        }
    }

    public void OnReset()
    {
        errorInputField.text = errorSentence;
        feedbackText.text = "";
        voiceStatusText.text = "";
        Debug.Log("Reset!");
    }
}