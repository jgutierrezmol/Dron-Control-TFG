using UnityEngine;

public enum MatchState
{
    Playing,
    Paused,
    Victory,
    Defeat
}

public class GameManager : MonoBehaviour
{
    [SerializeField] LevelConfig levelConfig;

    public LevelConfig LevelConfig => levelConfig;
    int countdownSecond = -1;

    public MatchState State { get; private set; } = MatchState.Playing;
    public int RemainingSeconds => Mathf.CeilToInt(timeRemaining);

    float timeRemaining;
    float lastScale = 1f;

    public static GameManager Instance { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        timeRemaining = levelConfig.LevelDurationSeconds;
        FindObjectOfType<DroneManager>().Configure();
        TimeManager.Instance.Apply(1f);
        AudioManager.PlayMusic(levelConfig.Music);
    }

    void Update()
    {
        if (State == MatchState.Playing)
        {
            timeRemaining -= Time.deltaTime;
            if (timeRemaining <= 0f)
            {
                timeRemaining = 0f;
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
            SetPlayingSpeed(0.5f);
        if (Input.GetKeyDown(KeyCode.Alpha2))
            SetPlayingSpeed(1f);
        if (Input.GetKeyDown(KeyCode.Alpha3))
            SetPlayingSpeed(2f);
    }

    public void TogglePause()
    {
        if (State == MatchState.Victory || State == MatchState.Defeat)
            return;

        if (InterfaceManager.Instance.MenuOpen)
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



    public void SetPlayingSpeed(float scale)
    {
        if (State == MatchState.Victory || State == MatchState.Defeat)
            return;
        
        if (InterfaceManager.Instance.MenuOpen)
            return;

        lastScale = scale;
        State = MatchState.Playing;
        TimeManager.Instance.Apply(scale);
    }

    void PlayCountdownTick()
    {
        int shown = RemainingSeconds;
        if (shown > levelConfig.LastSeconds || shown == countdownSecond)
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
        foreach (CityController city in CityController.GameCities)
        {
            if (!city.IsComplete)
                return false;
        }

        return true;
    }

    public int Score()
    {
        int score = 1;
        float fraction = timeRemaining / levelConfig.LevelDurationSeconds;
        foreach(var time in levelConfig.ScoreTimes)
        {
            if (fraction >= time)
                score++;
        }

        return score;
    }


    public void Follow()
    {
        if (State != MatchState.Paused)
            return;

        State = MatchState.Playing;
        TimeManager.Instance.Apply(lastScale);
    }
} 