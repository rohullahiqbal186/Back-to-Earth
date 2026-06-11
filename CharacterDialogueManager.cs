using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class CharacterDialogueManager : MonoBehaviour
{
    [System.Serializable]
    public class DialogueLine
    {
        public string character;
        [TextArea(2, 5)]
        public string text;
        public AudioClip audioClip;
        public string audioKey;
        public float displayDuration = 5f;
    }

    [System.Serializable]
    public class PhaseDialogue
    {
        public GameManager.GamePhase phase;
        public List<DialogueLine> lines = new List<DialogueLine>();
    }

    [Header("Dialogue Data")]
    public List<PhaseDialogue> phaseDialogues = new List<PhaseDialogue>();

    [Header("UI References")]
    public GameObject subtitlePanel;
    public TMP_Text characterNameText;
    public TMP_Text subtitleText;

    [Header("World Space Positioning")]
    [Tooltip("Place this Transform between your two characters at approx (0, 2.8, 3.5)")]
    public Transform dialoguePivot;
    public bool billboardToCamera = true;

    [Header("Appearance")]
    [SerializeField] float worldFontSize = 0.07f;
    public Color char1NameColor = new Color(0.2f, 0.8f, 1f);
    public Color char2NameColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] string char1Name = "Pangpang";

    void Start()
    {
        // Font size and style is set in the Inspector on the TMP_Text component directly.
        // We do NOT override it here so your Inspector settings are respected.

        HideSubtitle();

        if (GameManager.Instance != null)
            GameManager.Instance.OnPhaseChanged.AddListener(OnPhaseChanged);
        else
            Debug.LogWarning("[DialogueManager] GameManager not found.");
    }

    void Update()
    {
        if (billboardToCamera && subtitlePanel != null && subtitlePanel.activeSelf)
        {
            Camera cam = Camera.main;
            if (cam != null)
                subtitlePanel.transform.LookAt(
                    subtitlePanel.transform.position + cam.transform.rotation * Vector3.forward,
                    cam.transform.rotation * Vector3.up
                );
        }

        if (dialoguePivot != null && subtitlePanel != null)
            subtitlePanel.transform.position = dialoguePivot.position;
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnPhaseChanged.RemoveListener(OnPhaseChanged);
    }

    void OnPhaseChanged(GameManager.GamePhase phase)
    {
        if (phase == GameManager.GamePhase.Practice) return;
        var entry = phaseDialogues.Find(p => p.phase == phase);
        if (entry == null || entry.lines.Count == 0) return;
        StopAllCoroutines();
        StartCoroutine(PlayLines(entry.lines));
    }

    IEnumerator PlayLines(List<DialogueLine> lines)
    {
        yield return new WaitForSeconds(0.5f);

        foreach (var line in lines)
        {
            ShowSubtitle(line.character, line.text);

            float waitTime = line.displayDuration;
            if (line.audioClip != null)
            {
                AudioSource.PlayClipAtPoint(line.audioClip, GetPanelPosition());
                waitTime = line.audioClip.length + 0.5f;
            }
            else if (!string.IsNullOrEmpty(line.audioKey))
                AudioManager.Instance?.Play(line.audioKey);

            yield return new WaitForSeconds(waitTime);
        }

        yield return new WaitForSeconds(1f);
        HideSubtitle();
    }

    Vector3 GetPanelPosition()
    {
        if (dialoguePivot != null) return dialoguePivot.position;
        if (Camera.main != null) return Camera.main.transform.position;
        return Vector3.zero;
    }

    void ShowSubtitle(string character, string text)
    {
        if (subtitlePanel != null) subtitlePanel.SetActive(true);
        if (characterNameText != null)
        {
            characterNameText.text = character.ToUpper();
            characterNameText.color = character == char1Name ? char1NameColor : char2NameColor;
        }
        if (subtitleText != null)
            subtitleText.text = text;
    }

    void HideSubtitle()
    {
        if (subtitlePanel != null) subtitlePanel.SetActive(false);
    }

    [ContextMenu("Populate Default Dialogue")]
    public void PopulateDefaults()
    {
        phaseDialogues.Clear();

        phaseDialogues.Add(new PhaseDialogue
        {
            phase = GameManager.GamePhase.Intro,
            lines = new List<DialogueLine>
            {
                new DialogueLine { character = "Pangpang",
                    text = "Welcome to the spaceship! We need to sort everything before we return to Earth!",
                    displayDuration = 6f },
                new DialogueLine { character = "Mello",
                    text = "Put each item in the right bin — Crystals, Machine Parts, or Food!",
                    displayDuration = 6f }
            }
        });

        phaseDialogues.Add(new PhaseDialogue
        {
            phase = GameManager.GamePhase.MainGame,
            lines = new List<DialogueLine>
            {
                new DialogueLine { character = "Mello",
                    text = "Items are coming faster! Sort them all — Crystals, Machine Parts, Food!",
                    displayDuration = 6f }
            }
        });

        phaseDialogues.Add(new PhaseDialogue
        {
            phase = GameManager.GamePhase.DifficultyUp,
            lines = new List<DialogueLine>
            {
                new DialogueLine { character = "Pangpang",
                    text = "Look closely! Now food splits into Healthy Food and Space Snacks. Machine Parts split into Large Parts and Small Screws!",
                    displayDuration = 8f }
            }
        });

        phaseDialogues.Add(new PhaseDialogue
        {
            phase = GameManager.GamePhase.Ending,
            lines = new List<DialogueLine>
            {
                new DialogueLine { character = "All",
                    text = "Everything is sorted! Earth, here we come!",
                    displayDuration = 4f },
                new DialogueLine { character = "Pangpang",
                    text = "3... 2... 1... BLAST OFF!",
                    displayDuration = 4f }
            }
        });

        Debug.Log("[DialogueManager] Default dialogue populated.");
    }
}