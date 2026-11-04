using UnityEngine;

/// <summary>
/// Singleton owner of a single looping music <see cref="AudioSource"/> plus a small pool of
/// one-shot SFX <see cref="AudioSource"/>s created in <see cref="Awake"/>. Volume is layered as
/// masterVolume * (musicVolume | sfxVolume) * per-call volume, matching Unity's
/// <see cref="AudioSource.PlayOneShot(AudioClip, float)"/> volumeScale convention. Mirrors the
/// <see cref="TimeService"/> singleton pattern.
///
/// <para>Optionally, if <see cref="EventBus"/> is present in the project, this subscribes to
/// <see cref="PlayerDiedEvent"/> in <see cref="OnEnable"/> to play a serialized death sting via
/// <see cref="PlaySfx(AudioClip, float)"/>. This is a purely additive convenience — every other
/// member of this class works with no dependency on Core/EventBus, and the hook is a no-op if
/// <see cref="deathSting"/> is left unassigned.</para>
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("SFX Pool")]
    [Tooltip("Number of pooled one-shot SFX AudioSources created in Awake. PlaySfx round-robins across this pool.")]
    [SerializeField] private int sfxPoolSize = 4;

    [Header("Volume")]
    [Range(0f, 1f)]
    [Tooltip("Overall volume multiplier applied on top of musicVolume and sfxVolume.")]
    [SerializeField] private float masterVolume = 1f;

    [Range(0f, 1f)]
    [Tooltip("Volume multiplier applied to the music source, on top of masterVolume.")]
    [SerializeField] private float musicVolume = 1f;

    [Range(0f, 1f)]
    [Tooltip("Base volume multiplier applied to SFX sources, on top of masterVolume. Combined with the per-call volume passed to PlaySfx.")]
    [SerializeField] private float sfxVolume = 1f;

    [Header("Optional Integration")]
    [Tooltip("If EventBus is present, played via PlaySfx when a PlayerDiedEvent is published. Safe to leave unassigned.")]
    [SerializeField] private AudioClip deathSting;

    private AudioSource musicSource;
    private AudioSource[] sfxSources;
    private int nextSfxIndex;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;

        int poolSize = Mathf.Max(1, sfxPoolSize);
        sfxSources = new AudioSource[poolSize];
        for (int i = 0; i < poolSize; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.loop = false;
            source.playOnAwake = false;
            sfxSources[i] = source;
        }

        ApplyVolumes();
    }

    void OnEnable()
    {
        // Purely additive: AudioManager does not require EventBus to function, this just
        // lets it react to a death event if Core happens to be present in the project.
        EventBus.Subscribe<PlayerDiedEvent>(HandlePlayerDied);
    }

    void OnDisable()
    {
        EventBus.Unsubscribe<PlayerDiedEvent>(HandlePlayerDied);
    }

    private void HandlePlayerDied(PlayerDiedEvent evt)
    {
        PlaySfx(deathSting);
    }

    /// <summary>Plays <paramref name="clip"/> on the music source. No-op (with a warning) if <paramref name="clip"/> is null.</summary>
    public void PlayMusic(AudioClip clip, bool loop = true)
    {
        if (clip == null)
        {
            Debug.LogWarning("[AudioManager] PlayMusic called with a null clip.", this);
            return;
        }

        musicSource.clip = clip;
        musicSource.loop = loop;
        musicSource.Play();
    }

    /// <summary>Stops the music source, if playing.</summary>
    public void StopMusic()
    {
        musicSource.Stop();
    }

    /// <summary>
    /// Plays <paramref name="clip"/> once on the next pooled SFX source (round-robin), scaled by
    /// <paramref name="volume"/> on top of masterVolume * sfxVolume. No-op (with a warning) if
    /// <paramref name="clip"/> is null.
    /// </summary>
    public void PlaySfx(AudioClip clip, float volume = 1f)
    {
        if (clip == null)
        {
            Debug.LogWarning("[AudioManager] PlaySfx called with a null clip.", this);
            return;
        }

        AudioSource source = sfxSources[nextSfxIndex];
        nextSfxIndex = (nextSfxIndex + 1) % sfxSources.Length;

        source.volume = masterVolume * sfxVolume;
        source.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    /// <summary>Sets the master volume and re-applies it to the music source and SFX pool.</summary>
    public void SetMasterVolume(float value)
    {
        masterVolume = Mathf.Clamp01(value);
        ApplyVolumes();
    }

    /// <summary>Sets the music volume and re-applies it to the music source.</summary>
    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        ApplyVolumes();
    }

    /// <summary>Sets the base SFX volume and re-applies it to the SFX pool.</summary>
    public void SetSfxVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        musicSource.volume = masterVolume * musicVolume;

        float sfxBase = masterVolume * sfxVolume;
        for (int i = 0; i < sfxSources.Length; i++)
            sfxSources[i].volume = sfxBase;
    }
}
