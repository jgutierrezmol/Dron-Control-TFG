using UnityEngine;

public class DroneManager : MonoBehaviour
{
    public static DroneManager Instance { get; private set; }
    public int Available { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    public void Configure(int startingDrones)
    {
        Available = startingDrones;
    }

    public bool TryAssign()
    {
        if (Available <= 0)
            return false;

        Available--;
        return true;
    }

    public void Release()
    {
        Available++;
    }
}