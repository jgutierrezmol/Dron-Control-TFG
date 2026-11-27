using UnityEngine;

public class DroneManager : MonoBehaviour
{
    public DroneController prefab;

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

    public DroneController Spawn(RouteData route)
    {
        DroneController drone = Instantiate(prefab, route.points[0], Quaternion.identity);
        drone.Begin(route);
        route.drone = drone;
        return drone;
    }
}