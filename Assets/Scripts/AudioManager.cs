using System.Collections;
using UnityEngine;

/// <summary>
/// Singleton che gestisce tutta la logica audio del gioco.
/// Attacca questo script a un GameObject vuoto "AudioManager" in scena.
/// Tutti i clip vanno assegnati nell'Inspector — il gioco funziona silenzioso se non assegnati.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager I { get; private set; }

    // ── Clip Inspector ────────────────────────────────────────────────────────

    [Header("Music")]
    public AudioClip musicMenu;      // loop nel menu principale
    public AudioClip musicGame;      // loop durante Reveal + Play

    [Header("UI SFX")]
    public AudioClip sfxButtonClick; // ogni tap su bottone UI   → DM-CGS-01
    public AudioClip sfxLevelStart;  // transizione menu→reveal  → DM-CGS-40

    [Header("Gameplay SFX")]
    public AudioClip sfxCardReveal;     // oggetto appare (Reveal)  → DM-CGS-23
    public AudioClip sfxCardFlip;       // tap carta in Play        → DM-CGS-28
    public AudioClip sfxMatchSuccess;   // coppia corretta          → DM-CGS-26
    public AudioClip sfxMatchFail;      // coppia sbagliata         → DM-CGS-35
    public AudioClip sfxCountdownTick;  // tick timer ≤5s           → DM-CGS-21
    public AudioClip sfxWin;            // livello completato        → DM-CGS-26

    [Header("Settings")]
    [Range(0f, 1f)] public float musicVolume = 0.4f;
    [Range(0f, 1f)] public float sfxVolume   = 0.9f;

    // ── Sorgenti audio (create in codice) ────────────────────────────────────

    AudioSource musicSource;
    AudioSource sfxSource;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
        DontDestroyOnLoad(gameObject);

        musicSource        = gameObject.AddComponent<AudioSource>();
        musicSource.loop   = true;
        musicSource.volume = musicVolume;

        sfxSource        = gameObject.AddComponent<AudioSource>();
        sfxSource.loop   = false;
        sfxSource.volume = sfxVolume;
    }

    // ── API pubblica ──────────────────────────────────────────────────────────

    /// <summary>Riproduce un effetto sonoro one-shot. Null-safe.</summary>
    public void PlaySFX(AudioClip clip)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip, sfxVolume);
    }

    /// <summary>
    /// Avvia la musica con crossfade 0.5s. Se lo stesso clip è già in riproduzione, skip.
    /// </summary>
    public void PlayMusic(AudioClip clip)
    {
        if (clip == null) { StopMusic(); return; }
        if (musicSource.clip == clip && musicSource.isPlaying) return;
        StopAllCoroutines();
        StartCoroutine(CrossfadeMusic(clip));
    }

    /// <summary>Ferma la musica con fade-out 0.5s.</summary>
    public void StopMusic()
    {
        StopAllCoroutines();
        StartCoroutine(FadeOutMusic());
    }

    // ── Coroutine ─────────────────────────────────────────────────────────────

    IEnumerator CrossfadeMusic(AudioClip newClip)
    {
        const float duration = 0.5f;

        // Fade out
        float startVol = musicSource.volume;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            musicSource.volume = Mathf.Lerp(startVol, 0f, t / duration);
            yield return null;
        }

        musicSource.Stop();
        musicSource.clip = newClip;
        musicSource.Play();

        // Fade in
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            musicSource.volume = Mathf.Lerp(0f, musicVolume, t / duration);
            yield return null;
        }
        musicSource.volume = musicVolume;
    }

    IEnumerator FadeOutMusic()
    {
        const float duration = 0.5f;
        float startVol = musicSource.volume;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            musicSource.volume = Mathf.Lerp(startVol, 0f, t / duration);
            yield return null;
        }
        musicSource.Stop();
        musicSource.volume = musicVolume; // reset per il prossimo Play
    }
}
