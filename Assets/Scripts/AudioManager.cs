using UnityEngine;

/// <summary>
/// Simple audio manager for Coin, Win, Lose sound effects and optional background music.
/// If no AudioClip is assigned, procedural sounds are generated automatically.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources (auto-created if left empty)")]
    public AudioSource sfxSource;
    public AudioSource musicSource;

    [Header("Sound Effects (leave empty for auto-generated sounds)")]
    public AudioClip coinClip;
    public AudioClip winClip;
    public AudioClip loseClip;
    public AudioClip trapHitClip;
    public AudioClip keyClip;
    public AudioClip powerUpClip;

    [Header("Background Music (Optional)")]
    public AudioClip musicClip;
    [Range(0f, 1f)] public float musicVolume = 0.4f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
        }

        if (musicSource == null && musicClip != null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = musicVolume;
        }

        // Auto-generate sounds if none assigned
        if (coinClip    == null) coinClip    = GenerateCoinSound();
        if (winClip     == null) winClip     = GenerateWinSound();
        if (loseClip    == null) loseClip    = GenerateLoseSound();
        if (trapHitClip == null) trapHitClip = GenerateTrapHitSound();
        if (keyClip     == null) keyClip     = GenerateKeySound();
        if (powerUpClip == null) powerUpClip = GeneratePowerUpSound();
    }

    void Start()
    {
        if (musicSource != null && musicClip != null)
        {
            musicSource.clip = musicClip;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }
    }

    public void PlayCoinSound()
    {
        PlaySFX(coinClip);
    }

    public void PlayWinSound()
    {
        PlaySFX(winClip);
    }

    public void PlayLoseSound()
    {
        PlaySFX(loseClip);
    }

    public void PlayTrapHitSound()
    {
        PlaySFX(trapHitClip);
    }

    public void PlayKeySound()
    {
        PlaySFX(keyClip);
    }

    public void PlayPowerUpSound()
    {
        PlaySFX(powerUpClip);
    }

    void PlaySFX(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  Procedural Sound Generation
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Two-tone rising chime — classic arcade coin pickup.
    /// B5 (987 Hz) → E6 (1319 Hz), bright and satisfying.
    /// </summary>
    static AudioClip GenerateCoinSound()
    {
        int sampleRate = 44100;
        float duration = 0.25f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] data = new float[sampleCount];

        float freq1 = 987f;   // B5
        float freq2 = 1319f;  // E6
        float switchTime = 0.1f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float freq = t < switchTime ? freq1 : freq2;

            // Main sine + bright harmonic
            float sample = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.5f;
            sample += Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.2f;
            sample += Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * 0.1f;

            // Quick fade in and smooth fade out
            float fadeIn = Mathf.Clamp01(t / 0.005f);
            float fadeOut = Mathf.Clamp01((duration - t) / 0.08f);
            sample *= fadeIn * fadeOut * 0.7f;

            data[i] = sample;
        }

        AudioClip clip = AudioClip.Create("CoinSound", sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>
    /// Three-note rising fanfare — C5 → E5 → G5 with harmonics.
    /// </summary>
    static AudioClip GenerateWinSound()
    {
        int sampleRate = 44100;
        float duration = 0.8f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] data = new float[sampleCount];

        float[] freqs = { 523f, 659f, 784f }; // C5, E5, G5
        float noteLen = duration / freqs.Length;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            int noteIndex = Mathf.Min((int)(t / noteLen), freqs.Length - 1);
            float freq = freqs[noteIndex];
            float noteT = t - noteIndex * noteLen;

            float sample = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.4f;
            sample += Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.15f;
            sample += Mathf.Sin(2f * Mathf.PI * freq * 1.5f * t) * 0.1f;

            float fadeIn = Mathf.Clamp01(noteT / 0.01f);
            float fadeOut = Mathf.Clamp01((duration - t) / 0.15f);
            float noteFade = Mathf.Clamp01((noteLen - noteT) / 0.05f);
            sample *= fadeIn * fadeOut * noteFade * 0.7f;

            data[i] = sample;
        }

        AudioClip clip = AudioClip.Create("WinSound", sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>
    /// Dramatic retro game over sound: descending 8-bit / arcade sound with impactful thud.
    /// Drops through notes (F3 -> D3 -> B2 -> G#2) followed by a low rumble.
    /// </summary>
    static AudioClip GenerateLoseSound()
    {
        int sampleRate = 44100;
        float duration = 1.0f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] data = new float[sampleCount];

        float[] pitches = { 174.61f, 146.83f, 123.47f, 103.83f }; // F3, D3, B2, G#2
        float stepLen = 0.16f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float sample = 0f;

            if (t < stepLen * pitches.Length)
            {
                int stepIndex = Mathf.Min((int)(t / stepLen), pitches.Length - 1);
                float stepT = t - stepIndex * stepLen;
                float freq = pitches[stepIndex] * (1f - (stepT / stepLen) * 0.15f); // subtle slide down per step

                // Punchy square/sawtooth mix
                sample = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.45f;
                sample += Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * 0.2f;
                sample += ((t * freq % 1f) > 0.5f ? 0.2f : -0.2f); // square punch

                float stepFadeIn = Mathf.Clamp01(stepT / 0.005f);
                float stepFadeOut = Mathf.Clamp01((stepLen - stepT) / 0.03f);
                sample *= stepFadeIn * stepFadeOut;
            }
            else
            {
                // Final low explosion / hit thud at the end
                float hitT = t - stepLen * pitches.Length;
                float hitDuration = duration - stepLen * pitches.Length;
                float lowFreq = Mathf.Lerp(80f, 40f, hitT / hitDuration);
                sample = Mathf.Sin(2f * Mathf.PI * lowFreq * hitT) * 0.5f;

                // Add slight noise
                sample += (Random.value * 2f - 1f) * 0.15f * Mathf.Clamp01(1f - hitT / 0.2f);

                float fade = Mathf.Clamp01(1f - hitT / hitDuration);
                sample *= fade * fade;
            }

            data[i] = Mathf.Clamp(sample * 0.85f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("LoseSound", sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>Short sharp impact buzz when losing a heart.</summary>
    static AudioClip GenerateTrapHitSound()
    {
        int sampleRate = 44100;
        float duration = 0.28f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] data = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float freq = Mathf.Lerp(260f, 95f, t / duration);
            float sample = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.5f;
            sample += (Random.value * 2f - 1f) * 0.2f * Mathf.Clamp01(1f - t / 0.12f);
            float fade = Mathf.Clamp01(1f - t / duration);
            data[i] = Mathf.Clamp(sample * fade * 0.8f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("TrapHitSound", sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>Bright metallic chime for key collection & door unlock.</summary>
    static AudioClip GenerateKeySound()
    {
        int sampleRate = 44100;
        float duration = 0.45f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] data = new float[sampleCount];
        float[] notes = { 880f, 1174.66f, 1567.98f }; // A5, D6, G6
        float noteLen = duration / notes.Length;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            int idx = Mathf.Min((int)(t / noteLen), notes.Length - 1);
            float freq = notes[idx];
            float nt = t - idx * noteLen;
            float sample = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.45f +
                           Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.2f;
            float env = Mathf.Clamp01(nt / 0.008f) * Mathf.Clamp01((duration - t) / 0.1f);
            data[i] = Mathf.Clamp(sample * env * 0.7f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("KeySound", sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>Upward whoosh-chime for Speed Boost and Coin Magnet power-ups.</summary>
    static AudioClip GeneratePowerUpSound()
    {
        int sampleRate = 44100;
        float duration = 0.4f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] data = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float freq = Mathf.Lerp(440f, 1320f, t / duration);
            float sample = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.45f +
                           Mathf.Sin(2f * Mathf.PI * freq * 1.5f * t) * 0.2f;
            float env = Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((duration - t) / 0.1f);
            data[i] = Mathf.Clamp(sample * env * 0.7f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("PowerUpSound", sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
