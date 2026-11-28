using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public bool muted;

    public AudioClip pointClip;
    public AudioClip routeClip;
    public AudioClip deleteClip;
    public AudioClip errorClip;
    public AudioClip loadClip;
    public AudioClip unloadClip;
    public AudioClip stopClip;
    public AudioClip startClip;
    public AudioClip rechargeClip;
    public AudioClip repairStartClip;
    public AudioClip repairEndClip;
    public AudioClip alarmClip;
    public AudioClip crashClip;
    public AudioClip tenSecondsClip;
    public AudioClip timeUpClip;
    public AudioClip pauseClip;
    public AudioClip victoryClip;
    public AudioClip defeatClip;
    public AudioClip levelUpClip;
    public AudioClip unlockClip;

    AudioSource source;

    void Awake()
    {
        Instance = this;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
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
    public static void Load() { Play(Instance != null ? Instance.loadClip : null); }
    public static void Unload() { Play(Instance != null ? Instance.unloadClip : null); }
    public static void StopDrone() { Play(Instance != null ? Instance.stopClip : null); }
    public static void StartDrone() { Play(Instance != null ? Instance.startClip : null); }
    public static void Recharge() { Play(Instance != null ? Instance.rechargeClip : null); }
    public static void RepairStart() { Play(Instance != null ? Instance.repairStartClip : null); }
    public static void RepairEnd() { Play(Instance != null ? Instance.repairEndClip : null); }
    public static void Alarm() { Play(Instance != null ? Instance.alarmClip : null); }
    public static void Crash() { Play(Instance != null ? Instance.crashClip : null); }
    public static void TenSeconds() { Play(Instance != null ? Instance.tenSecondsClip : null); }
    public static void TimeUp() { Play(Instance != null ? Instance.timeUpClip : null); }
    public static void PauseGame() { Play(Instance != null ? Instance.pauseClip : null); }
    public static void Victory() { Play(Instance != null ? Instance.victoryClip : null); }
    public static void Defeat() { Play(Instance != null ? Instance.defeatClip : null); }
    public static void LevelUp() { Play(Instance != null ? Instance.levelUpClip : null); }
    public static void Unlock() { Play(Instance != null ? Instance.unlockClip : null); }
}