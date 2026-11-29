using UnityEngine;

/// <summary>
/// Simple audio manager for Coin, Win, Lose sound effects and optional background music.
/// Attach to an "AudioManager" GameObject and assign AudioClips in the Inspector.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources (auto-created if left empty)")]
    public AudioSource sfxSource;
    public AudioSource musicSource;

    [Header("Sound Effects")]
    public AudioClip coinClip;
    public AudioClip winClip;
    public AudioClip loseClip;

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

    void PlaySFX(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }
}
