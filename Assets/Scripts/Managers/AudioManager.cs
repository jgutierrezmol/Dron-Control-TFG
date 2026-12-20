using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    AudioSource musicSource;
    AudioSource oneShotSource;
    AudioSource alarmSource;
    AudioSource moveSource;
    AudioSource waitSource;

    int alarmPairs;
    int movingDrones;
    int waitingDrones;

    [SerializeField] bool musicMuted;
    [SerializeField] [Range(0f, 1f)] float musicVolume = 1f;

    [SerializeField] bool effectsMuted;
    [SerializeField] [Range(0f, 1f)] float effectsVolume = 1f;

    [SerializeField] AudioClip menuMusic;

    [SerializeField] AudioClip pointClip;
    [SerializeField] AudioClip routeClip;
    [SerializeField] AudioClip deleteClip;
    [SerializeField] AudioClip errorClip;
    [SerializeField] AudioClip takeOffClip;
    [SerializeField] AudioClip landingClip;
    [SerializeField] AudioClip rechargeClip;
    [SerializeField] AudioClip crashClip;
    [SerializeField] AudioClip lastSecondsClip;
    [SerializeField] AudioClip victoryClip;
    [SerializeField] AudioClip failClip;
    [SerializeField] AudioClip successClip;

    [SerializeField] AudioClip alarmClip;
    [SerializeField] AudioClip moveClip;
    [SerializeField] AudioClip waitClip;

    public float MusicVolume => musicVolume;
    public bool MusicMuted => musicMuted;
    public float EffectsVolume => effectsVolume;
    public bool EffectsMuted => effectsMuted;

    void Awake()
    {
        Instance = this;

        musicSource = CreateSource(true);
        musicVolume = PlayerPrefs.GetFloat("musicVolume", musicVolume);
        musicMuted = PlayerPrefs.GetInt("musicMuted", 0) == 1;
        ApplyVolumeMusic();

        oneShotSource = CreateSource(false);
        alarmSource = CreateSource(true);
        moveSource = CreateSource(true);
        waitSource = CreateSource(true);

        effectsVolume = PlayerPrefs.GetFloat("effectsVolume", effectsVolume);
        effectsMuted = PlayerPrefs.GetInt("effectsMuted", 0) == 1;
        ApplyVolumeEffects();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    AudioSource CreateSource(bool loop)
    {
        AudioSource created = gameObject.AddComponent<AudioSource>();
        created.playOnAwake = false;
        created.loop = loop;
        return created;
    }

    #region Volume
    void ApplyVolumeMusic()
    {
        musicSource.volume = musicMuted ? 0f : musicVolume;
    }

    void ApplyVolumeEffects()
    {
        float volume = effectsMuted ? 0f : effectsVolume;
        oneShotSource.volume = volume;
        alarmSource.volume = volume;
        moveSource.volume = volume;
        waitSource.volume = volume;
    }

    public void SetMusicVolume(float volume)
    {
        musicVolume = volume;
        PlayerPrefs.SetFloat("musicVolume", volume);
        ApplyVolumeMusic();
    }

    public void SetMusicMuted(bool muted)
    {
        musicMuted = muted;
        PlayerPrefs.SetInt("musicMuted", muted ? 1 : 0);
        ApplyVolumeMusic();
    }

    public void SetEffectsVolume(float volume)
    {
        effectsVolume = volume;
        PlayerPrefs.SetFloat("effectsVolume", volume);
        ApplyVolumeEffects();
    }

    public void SetEffectsMuted(bool muted)
    {
        effectsMuted = muted;
        PlayerPrefs.SetInt("effectsMuted", muted ? 1 : 0);
        ApplyVolumeEffects();
    }

    #endregion Volume

    #region Music
    public void PlayMusic(AudioClip clip)
    {
        if (clip != null && (musicSource.clip != clip || !musicSource.isPlaying))
        { 
            musicSource.Stop();
            musicSource.clip = clip;
            musicSource.Play();
        }
    }

    public void MenuMusic() { PlayMusic(menuMusic); }

    #endregion Music

    #region loopClips
    void Update()
    {
        if (Time.timeScale <= 0f)
        {
            if (alarmSource.isPlaying)
                alarmSource.Stop();
            return;
        }

        if (alarmPairs > 0 && !alarmSource.isPlaying && alarmClip != null)
        {
            alarmSource.clip = alarmClip;
            alarmSource.Play();
        }
    }

    public void BeginAlarm()
    {
        alarmPairs++;
        RefreshLoop(alarmSource, alarmClip, alarmPairs);
    }

    public void EndAlarm()
    {
        alarmPairs = Mathf.Max(0, alarmPairs - 1);
        RefreshLoop(alarmSource, alarmClip, alarmPairs);
    }
    
    public void BeginMove()
    {
        movingDrones++;
        RefreshLoop(moveSource, moveClip, movingDrones);
    }

    public void EndMove()
    {
        movingDrones = Mathf.Max(0, movingDrones - 1);
        RefreshLoop(moveSource, moveClip, movingDrones);
    }

    public void BeginWait()
    {
        waitingDrones++;
        RefreshLoop(waitSource, waitClip, waitingDrones);
    }

    public void EndWait()
    {
        waitingDrones = Mathf.Max(0, waitingDrones - 1);
        RefreshLoop(waitSource, waitClip, waitingDrones);
    }

    void RefreshLoop(AudioSource loopSource, AudioClip clip, int count)
    {
        if (count <= 0 || clip == null)
        {
            loopSource.Stop();
            return;
        }

        if (loopSource.isPlaying)
            return;

        loopSource.clip = clip;
        loopSource.Play();
    }

    #endregion loopClips

    #region oneShotClips
    void Play(AudioClip clip)
    {
        if (clip == null)
            return;
        oneShotSource.PlayOneShot(clip);
    }
    public void Point() { Play(pointClip); }
    public void Route() { Play(routeClip); }
    public void Delete() { Play(deleteClip); }
    public void Error() { Play(errorClip); }
    public void TakeOff() { Play(takeOffClip); }
    public void Landing() { Play(landingClip); }
    public void Recharge() { Play(rechargeClip); }
    public void Crash() { Play(crashClip); }

    public void LastSeconds() { Play(lastSecondsClip); }

    public void Victory() { Play(victoryClip); }

    public void Fail() { Play(failClip); }
    public void Success() { Play(successClip); }

    #endregion oneShotClips
}