using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    AudioSource alarmSource;
    AudioSource moveSource;
    AudioSource waitSource;
    int alarmPairs;
    int movingDrones;
    int waitingDrones;

    [SerializeField] bool muted;
    [SerializeField] [Range(0f, 1f)] float musicVolume = 1f;
    [SerializeField] AudioClip menuMusic;

    [SerializeField] AudioClip pointClip;
    [SerializeField] AudioClip routeClip;
    [SerializeField] AudioClip deleteClip;
    [SerializeField] AudioClip errorClip;
    [SerializeField] AudioClip takeOffClip;
    [SerializeField] AudioClip landingClip;
    [SerializeField] AudioClip rechargeClip;
    [SerializeField] AudioClip alarmClip;
    [SerializeField] AudioClip crashClip;
    [SerializeField] AudioClip lastSecondsClip;
    [SerializeField] AudioClip victoryClip;
    [SerializeField] AudioClip failClip;
    [SerializeField] AudioClip successClip;
    [SerializeField] AudioClip moveClip;
    [SerializeField] AudioClip waitClip;

    AudioSource source;
    AudioSource musicSource;

    void Awake()
    {
        Instance = this;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        alarmSource = gameObject.AddComponent<AudioSource>();
        alarmSource.playOnAwake = false;
        alarmSource.spatialBlend = 0f;
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        moveSource = gameObject.AddComponent<AudioSource>();
        moveSource.playOnAwake = false;
        moveSource.loop = true;
        moveSource.spatialBlend = 0f;
        waitSource = gameObject.AddComponent<AudioSource>();
        waitSource.playOnAwake = false;
        waitSource.loop = true;
        waitSource.spatialBlend = 0f;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public static void PlayMusic(AudioClip clip)
    {
        if (Instance == null)
            return;
        if (clip != null && Instance.musicSource.clip == clip && Instance.musicSource.isPlaying)
            return;

        Instance.musicSource.Stop();
        Instance.musicSource.clip = clip;
        if (clip == null)
            return;

        Instance.musicSource.loop = true;
        Instance.musicSource.volume = Instance.muted ? 0f : Instance.musicVolume;
        Instance.musicSource.Play();
    }

    public static void PlayMenuMusic()
    {
        PlayMusic(Instance != null ? Instance.menuMusic : null);
    }

    static void Play(AudioClip clip)
    {
        if (Instance == null || Instance.muted || clip == null)
            return;
        Instance.source.PlayOneShot(clip);
    }

    public static void Point() { Play(Instance != null ? Instance.pointClip : null); }
    public static void Route() { Play(Instance != null ? Instance.routeClip : null); }
    public static void Delete() { Play(Instance != null ? Instance.deleteClip : null); }
    public static void Error() { Play(Instance != null ? Instance.errorClip : null); }
    public static void TakeOff() { Play(Instance != null ? Instance.takeOffClip : null); }
    public static void Landing() { Play(Instance != null ? Instance.landingClip : null); }

    public static float TakeOffDuration()
    {
        if (Instance == null || Instance.takeOffClip == null)
            return 0f;
        return Instance.takeOffClip.length;
    }

    public static void Recharge() { Play(Instance != null ? Instance.rechargeClip : null); }
    public static void BeginAlarm()
    { 
        if (Instance == null || Instance.muted || Instance.alarmClip == null)
            return;

        Instance.alarmPairs++;
        if (Instance.alarmSource.isPlaying)
            return;

        Instance.alarmSource.clip = Instance.alarmClip;
        Instance.alarmSource.loop = true;
        Instance.alarmSource.Play();
    }

    public static void EndAlarm()
    {
        if (Instance == null)
            return;

        Instance.alarmPairs = Mathf.Max(0, Instance.alarmPairs - 1);
        if (Instance.alarmPairs == 0)
            Instance.alarmSource.Stop();
    }

    public static void BeginMove()
    {
        if (Instance == null)
            return;

        Instance.movingDrones++;
        Instance.RefreshMove();
    }

    public static void EndMove()
    {
        if (Instance == null)
            return;

        Instance.movingDrones = Mathf.Max(0, Instance.movingDrones - 1);
        Instance.RefreshMove();
    }

    void RefreshMove()
    {
        if (movingDrones <= 0 || muted || moveClip == null)
        {
            if (moveSource.isPlaying)
                moveSource.Stop();
            return;
        }

        if (moveSource.isPlaying && moveSource.clip == moveClip)
            return;

        moveSource.clip = moveClip;
        moveSource.loop = true;
        moveSource.Play();
    }

    public static void BeginWait()
    {
        if (Instance == null)
            return;

        Instance.waitingDrones++;
        Instance.RefreshWait();
    }

    public static void EndWait()
    {
        if (Instance == null)
            return;

        Instance.waitingDrones = Mathf.Max(0, Instance.waitingDrones - 1);
        Instance.RefreshWait();
    }

    void RefreshWait()
    {
        if (waitingDrones <= 0 || muted || waitClip == null)
        {
            if (waitSource.isPlaying)
                waitSource.Stop();
            return;
        }

        if (waitSource.isPlaying && waitSource.clip == waitClip)
            return;

        waitSource.clip = waitClip;
        waitSource.loop = true;
        waitSource.Play();
    }

    public static void Crash() { Play(Instance != null ? Instance.crashClip : null); }
    public static void LastSeconds() { Play(Instance != null ? Instance.lastSecondsClip : null); }
    public static void Victory() { Play(Instance != null ? Instance.victoryClip : null); }
    public static void Fail() { Play(Instance != null ? Instance.failClip : null); }
    public static void Success() { Play(Instance != null ? Instance.successClip : null); }
}