using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class GazeTracker : MonoBehaviour
{
    [Header("Eye Gaze Objects")]
    public GameObject eyeGazeLeft;
    public GameObject eyeGazeRight;

    [Header("Raycast Settings")]
    public float gazeDistance = 5f;
    public float gazeHighlightTime = 5f;

    [Header("Target Text")]
    public TMP_Text targetSentenceText;
    public TMP_Text errorSentenceText;

    [Header("Input Field")]
    public TMP_InputField errorInputField;

    [Header("Highlight Color")]
    public Color highlightColor = Color.yellow;
    public Color normalColor = Color.white;

    public Vector3 CombinedGazeDirection { get; private set; }

    private Transform leftGazeTransform;
    private Transform rightGazeTransform;

    private int currentWordIndex = -1;
    private TMP_Text currentGazedText = null;
    private float gazeTimer = 0f;

    private Dictionary<TMP_Text, HashSet<int>> highlightedWords
        = new Dictionary<TMP_Text, HashSet<int>>();

    void Start()
    {
        if (eyeGazeLeft != null) leftGazeTransform = eyeGazeLeft.transform;
        if (eyeGazeRight != null) rightGazeTransform = eyeGazeRight.transform;

        if (targetSentenceText != null)
            highlightedWords[targetSentenceText] = new HashSet<int>();
        if (errorSentenceText != null)
            highlightedWords[errorSentenceText] = new HashSet<int>();
    }

    void Update()
    {
        if (leftGazeTransform != null && rightGazeTransform != null)
        {
            Vector3 leftDir = leftGazeTransform.forward;
            Vector3 rightDir = rightGazeTransform.forward;
            CombinedGazeDirection = ((leftDir + rightDir) * 0.5f).normalized;
        }
        else
        {
            CombinedGazeDirection = Camera.main.transform.forward;
        }

        DetectGazedWord();
    }

    void DetectGazedWord()
    {
        Vector3 origin = Camera.main.transform.position;
        int newWordIndex = -1;
        TMP_Text newGazedText = null;

        int targetWord = GetGazedWordIndex(targetSentenceText, origin, out bool hitTarget);
        if (hitTarget)
        {
            newGazedText = targetSentenceText;
            newWordIndex = targetWord;
        }
        else
        {
            int errorWord = GetGazedWordIndex(errorSentenceText, origin, out bool hitError);
            if (hitError)
            {
                newGazedText = errorSentenceText;
                newWordIndex = errorWord;
            }
        }

        if (newWordIndex != currentWordIndex || newGazedText != currentGazedText)
        {
            gazeTimer = 0f;
            currentWordIndex = newWordIndex;
            currentGazedText = newGazedText;
        }

        if (currentWordIndex >= 0 && currentGazedText != null)
        {
            gazeTimer += Time.deltaTime;
            if (gazeTimer >= gazeHighlightTime)
            {
                HighlightWord(currentGazedText, currentWordIndex);
                gazeTimer = 0f;
            }
        }
    }

    int GetGazedWordIndex(TMP_Text tmpText, Vector3 origin, out bool hit)
    {
        hit = false;
        if (tmpText == null) return -1;

        tmpText.ForceMeshUpdate();

        RectTransform rect = tmpText.GetComponent<RectTransform>();
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);

        Plane textPlane = new Plane(tmpText.transform.forward, corners[0]);
        Ray ray = new Ray(origin, CombinedGazeDirection);

        if (!textPlane.Raycast(ray, out float enter)) return -1;
        if (enter > gazeDistance) return -1;

        Vector3 hitPoint = ray.GetPoint(enter);
        Vector3 localPoint = tmpText.transform.InverseTransformPoint(hitPoint);

        TMP_TextInfo textInfo = tmpText.textInfo;
        for (int w = 0; w < textInfo.wordCount; w++)
        {
            TMP_WordInfo wordInfo = textInfo.wordInfo[w];
            if (wordInfo.characterCount == 0) continue;

            Bounds wordBounds = GetWordBounds(tmpText, wordInfo);
            if (wordBounds.Contains(localPoint))
            {
                hit = true;
                return w;
            }
        }
        return -1;
    }

    Bounds GetWordBounds(TMP_Text tmpText, TMP_WordInfo wordInfo)
    {
        TMP_TextInfo textInfo = tmpText.textInfo;
        Vector3 min = Vector3.positiveInfinity;
        Vector3 max = Vector3.negativeInfinity;

        for (int i = wordInfo.firstCharacterIndex;
             i < wordInfo.firstCharacterIndex + wordInfo.characterCount; i++)
        {
            if (i >= textInfo.characterCount) break;
            TMP_CharacterInfo charInfo = textInfo.characterInfo[i];
            if (!charInfo.isVisible) continue;

            min = Vector3.Min(min, charInfo.bottomLeft);
            max = Vector3.Max(max, charInfo.topRight);
        }

        if (min == Vector3.positiveInfinity) return new Bounds();
        return new Bounds((min + max) * 0.5f, max - min);
    }

    void HighlightWord(TMP_Text tmpText, int wordIndex)
    {
        if (!highlightedWords.ContainsKey(tmpText)) return;
        if (highlightedWords[tmpText].Contains(wordIndex)) return;

        highlightedWords[tmpText].Add(wordIndex);

        TMP_TextInfo textInfo = tmpText.textInfo;
        if (wordIndex >= textInfo.wordCount) return;

        TMP_WordInfo wordInfo = textInfo.wordInfo[wordIndex];

        for (int i = wordInfo.firstCharacterIndex;
             i < wordInfo.firstCharacterIndex + wordInfo.characterCount; i++)
        {
            if (i >= textInfo.characterCount) break;
            int meshIndex = textInfo.characterInfo[i].materialReferenceIndex;
            int vertexIndex = textInfo.characterInfo[i].vertexIndex;

            Color32[] colors = textInfo.meshInfo[meshIndex].colors32;
            colors[vertexIndex + 0] = highlightColor;
            colors[vertexIndex + 1] = highlightColor;
            colors[vertexIndex + 2] = highlightColor;
            colors[vertexIndex + 3] = highlightColor;
        }

        tmpText.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        Debug.Log("Highlighted word: " + wordInfo.GetWord());

        // 如果注视的是 ErrorSentenceText，把光标移动到输入框对应单词前面
        if (tmpText == errorSentenceText && errorInputField != null)
        {
            string inputText = errorInputField.text;
            string gazedWord = wordInfo.GetWord();

            int charIndex = FindWordPosition(inputText, gazedWord, wordIndex);
            if (charIndex >= 0)
            {
                errorInputField.ActivateInputField();
                errorInputField.stringPosition = charIndex;
                Debug.Log("Cursor moved to position: " + charIndex);
            }
        }
    }

    int FindWordPosition(string text, string word, int wordIndex)
    {
        int count = 0;
        int searchFrom = 0;

        while (searchFrom < text.Length)
        {
            int found = text.IndexOf(word, searchFrom,
                        System.StringComparison.OrdinalIgnoreCase);
            if (found < 0) break;

            bool validStart = found == 0 || !char.IsLetterOrDigit(text[found - 1]);
            bool validEnd = found + word.Length >= text.Length ||
                            !char.IsLetterOrDigit(text[found + word.Length]);

            if (validStart && validEnd)
            {
                if (count == wordIndex) return found;
                count++;
            }
            searchFrom = found + 1;
        }
        return -1;
    }
}
