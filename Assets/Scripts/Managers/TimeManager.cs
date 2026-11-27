using UnityEngine;

public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance { get; private set; }

    public float CurrentScale { get; private set; } = 1f;

    void Awake()
    {
        Instance = this;
        Apply(1f);
    }

    public void Apply(float scale)
    {
        CurrentScale = scale;
        Time.timeScale = scale;
    }
}