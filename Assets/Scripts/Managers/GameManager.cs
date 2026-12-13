using UnityEngine;
using TMPro;

public enum MatchState
{
    Playing,
    Paused,
    Victory,
    Defeat
}

public class GameManager : MonoBehaviour
{
    public LevelConfig levelConfig;
    public TextMeshProUGUI clockText;
    public int targetCityLevel = 3;
    public int lastSeconds = 10;
    int countdownSecond = -1;

    public MatchState State { get; private set; } = MatchState.Playing;

    float remaining;
    float lastScale = 1f;

    public static GameManager Instance { get; private set; }

    void Awake()
    {
        Instance = this;
        FindObjectOfType<DroneManager>().Configure(levelConfig.startingDrones);
    }

    void Start()
    {
        remaining = levelConfig.levelDurationSeconds;
        TimeManager.Instance.Apply(1f);
        RefreshClock();
        AudioManager.PlayMusic(levelConfig.music);
    }

    void Update()
    {
        if (State == MatchState.Playing)
        {
            remaining -= Time.deltaTime;
            if (remaining <= 0f)
            {
                remaining = 0f;
                Enter(MatchState.Defeat);
            }
            else if (CitiesReachedTarget())
            {
                Enter(MatchState.Victory);
            }
            else
                PlayCountdownTick();
        }

        if (Input.GetKeyDown(KeyCode.Space))
            TogglePause();
        if (Input.GetKeyDown(KeyCode.Alpha1))
            Slow();
        if (Input.GetKeyDown(KeyCode.Alpha2))
            Normal();
        if (Input.GetKeyDown(KeyCode.Alpha3))
            Fast();

        RefreshClock();
    }

    public void TogglePause()
    {
        if (State == MatchState.Victory || State == MatchState.Defeat)
            return;

        if (State == MatchState.Paused)
        {
            State = MatchState.Playing;
            TimeManager.Instance.Apply(lastScale);
            return;
        }

        lastScale = TimeManager.Instance.CurrentScale;
        if (lastScale <= 0f)
            lastScale = 1f;
        State = MatchState.Paused;
        TimeManager.Instance.Apply(0f);
    }

    public void Slow()
    {
        SetPlayingSpeed(0.5f);
    }

    public void Normal()
    {
        SetPlayingSpeed(1f);
    }

    public void Fast()
    {
        SetPlayingSpeed(2f);
    }

    void SetPlayingSpeed(float scale)
    {
        if (State == MatchState.Victory || State == MatchState.Defeat)
            return;

        lastScale = scale;
        State = MatchState.Playing;
        TimeManager.Instance.Apply(scale);
    }

    void PlayCountdownTick()
    {
        int shown = Mathf.CeilToInt(remaining);
        if (shown > lastSeconds || shown == countdownSecond)
            return;

        countdownSecond = shown;
        AudioManager.LastSeconds();
    }

    void Enter(MatchState next)
    {
        State = next;
        TimeManager.Instance.Apply(0f);
    }

    bool CitiesReachedTarget()
    {
        CityController[] cities = FindObjectsOfType<CityController>();
        if (cities.Length == 0)
            return false;

        foreach (CityController city in cities)
        {
            if (!city.IsComplete)
                return false;
        }

        return true;
    }

    void RefreshClock()
    {
        int total = Mathf.CeilToInt(remaining);
        int minutes = total / 60;
        int seconds = total % 60;
        clockText.text = minutes.ToString("00") + ":" + seconds.ToString("00");
    }

    public int ScoreIcons()
    {
        float fraction = remaining / levelConfig.levelDurationSeconds;
        if (fraction >= levelConfig.fiveDronesAt)
            return 5;
        if (fraction >= levelConfig.fourDronesAt)
            return 4;
        if (fraction >= levelConfig.threeDronesAt)
            return 3;
        if (fraction >= levelConfig.twoDronesAt)
            return 2;
        return 1;
    }

    public void OpenPauseMenu()
    {
        if (State == MatchState.Victory || State == MatchState.Defeat)
            return;

        if (State == MatchState.Playing)
        {
            lastScale = TimeManager.Instance.CurrentScale;
            if (lastScale <= 0f)
                lastScale = 1f;
            State = MatchState.Paused;
            TimeManager.Instance.Apply(0f);
        }
    }

    public void Follow()
    {
        if (State != MatchState.Paused)
            return;

        State = MatchState.Playing;
        TimeManager.Instance.Apply(lastScale);
    }
}