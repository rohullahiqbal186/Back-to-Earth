using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    [System.Serializable]
    public class SoundEntry
    {
        public string key;
        public AudioClip clip;
        [Range(0f, 1f)]
        public float volume = 1f;
    }

    [Header("Sound Library")]
    [Tooltip("Add one entry per key. Required: sort_correct, sort_wrong, item_grab, bin_appear")]
    public List<SoundEntry> sounds = new List<SoundEntry>();

    [Header("Background Music")]
    public AudioClip backgroundMusic;
    [Range(0f, 1f)] public float musicVolume = 0.35f;

    [Header("Music Phase Volumes")]
    [Range(0f, 1f)][SerializeField] float mainGameMusicVolume = 0.35f;
    [Range(0f, 1f)][SerializeField] float difficultyMusicVolume = 0.6f;
    [SerializeField] float musicFadeDuration = 2f;

    AudioSource _musicSource;
    AudioSource _sfxSource;

    void Start()
    {
        _sfxSource = gameObject.AddComponent<AudioSource>();
        _sfxSource.spatialBlend = 0f;
        _sfxSource.playOnAwake = false;

        if (backgroundMusic != null)
        {
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.clip = backgroundMusic;
            _musicSource.loop = true;
            _musicSource.volume = musicVolume;
            _musicSource.spatialBlend = 0f;
            _musicSource.playOnAwake = false;
            _musicSource.Play();
            Debug.Log("[AudioManager] Background music started.");
        }

        if (GameManager.Instance != null)
            GameManager.Instance.OnPhaseChanged.AddListener(OnPhaseChanged);
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnPhaseChanged.RemoveListener(OnPhaseChanged);
    }

    // ── Phase-based music volume ──────────────────
    void OnPhaseChanged(GameManager.GamePhase phase)
    {
        if (_musicSource == null) return;
        switch (phase)
        {
            case GameManager.GamePhase.Intro:
                StartCoroutine(FadeMusic(musicVolume, musicFadeDuration));
                break;
            case GameManager.GamePhase.MainGame:
                StartCoroutine(FadeMusic(mainGameMusicVolume, musicFadeDuration));
                break;
            case GameManager.GamePhase.DifficultyUp:
                StartCoroutine(FadeMusic(difficultyMusicVolume, musicFadeDuration));
                break;
            case GameManager.GamePhase.LevelTransition:
                // Fade music down during black screen
                StartCoroutine(FadeMusic(musicVolume * 0.3f, 0.5f));
                break;
            case GameManager.GamePhase.Ending:
                StartCoroutine(FadeMusic(0f, 3f));
                break;
        }
    }

    IEnumerator FadeMusic(float targetVolume, float duration)
    {
        if (_musicSource == null) yield break;
        float startVol = _musicSource.volume;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            _musicSource.volume = Mathf.Lerp(startVol, targetVolume, t / duration);
            yield return null;
        }
        _musicSource.volume = targetVolume;
    }

    // ── Play 2D sound by key ──────────────────────
    public void Play(string key)
    {
        var entry = sounds.Find(s => s.key == key);
        if (entry == null || entry.clip == null)
        {
            Debug.LogWarning($"[AudioManager] Key not found: '{key}'. " +
                             "Add it to Sound Library in Inspector.");
            return;
        }
        _sfxSource.PlayOneShot(entry.clip, entry.volume);
    }

    // ── Returns clip so caller can use PlayClipAtPoint ──
    // Used by GrabbableItem for 3D spatial audio from bin
    public AudioClip GetClip(string key)
    {
        var entry = sounds.Find(s => s.key == key);
        if (entry != null && entry.clip != null) return entry.clip;
        Debug.LogWarning($"[AudioManager] GetClip — key not found: '{key}'");
        return null;
    }

    // ── Play sound at world position (3D spatial) ──
    public void PlayAt(string key, Vector3 worldPosition)
    {
        var clip = GetClip(key);
        if (clip == null) return;
        var entry = sounds.Find(s => s.key == key);
        AudioSource.PlayClipAtPoint(clip, worldPosition, entry?.volume ?? 1f);
    }

    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        if (_musicSource != null) _musicSource.volume = musicVolume;
    }
}