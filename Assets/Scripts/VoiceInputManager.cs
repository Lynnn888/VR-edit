using UnityEngine;
using TMPro;
using Meta.WitAi;
using Meta.WitAi.Events;

public class VoiceInputManager : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text voiceDisplayText;
    public TextEditingPanel textEditingPanel;

    [Header("Wit")]
    public Wit wit;

    private bool isListening = false;

    void Start()
    {
        if (wit != null)
        {
            wit.VoiceEvents.OnFullTranscription.AddListener(OnTranscription);
            wit.VoiceEvents.OnStartListening.AddListener(OnStartListening);
            wit.VoiceEvents.OnStoppedListening.AddListener(OnStopListening);
        }
    }

    public void ToggleVoice()
    {
        Debug.Log("ToggleVoice called, isListening: " + isListening);
        if (!isListening) StartVoice();
        else StopVoice();
    }

    public void StartVoice()
    {
        if (isListening) return;
        isListening = true;
        Debug.Log("StartVoice called, wit is: " + (wit == null ? "NULL" : "OK"));
        if (wit == null) return;
        wit.Activate();
        if (voiceDisplayText != null)
            voiceDisplayText.text = "Listening...";
    }

    public void StopVoice()
    {
        Debug.Log("StopVoice called");
        if (!isListening) return;
        isListening = false;
        if (wit == null) return;
        wit.Deactivate();
        if (voiceDisplayText != null)
            voiceDisplayText.text = "Voice off.";
    }

    void OnTranscription(string transcription)
    {
        Debug.Log("Transcription: " + transcription);
        if (voiceDisplayText != null)
            voiceDisplayText.text = "Voice: " + transcription;
        textEditingPanel?.InsertVoiceText(transcription);
    }

    void OnStartListening()
    {
        isListening = true;
        if (voiceDisplayText != null)
            voiceDisplayText.text = "Listening...";
        Debug.Log("OnStartListening triggered");
    }

    void OnStopListening()
    {
        isListening = false;
        if (voiceDisplayText != null)
            voiceDisplayText.text = "Voice off.";
        Debug.Log("OnStopListening triggered");
    }

    void OnDestroy()
    {
        if (wit != null)
        {
            wit.VoiceEvents.OnFullTranscription.RemoveListener(OnTranscription);
            wit.VoiceEvents.OnStartListening.RemoveListener(OnStartListening);
            wit.VoiceEvents.OnStoppedListening.RemoveListener(OnStopListening);
        }
    }
}