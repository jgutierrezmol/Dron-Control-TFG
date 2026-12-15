using System.Collections;
using UnityEngine;
using static LevelConfig;

public class DroneManager : MonoBehaviour
{
    public DroneController prefab;

    public static DroneManager Instance { get; private set; }

    public int Repairing { get; private set; }

    public const int FleetSize = 4;
    int unlocked;
    public int Available { get; private set; }
    void Awake()
    {
        Instance = this;
    }

    public void Configure()
    {
        unlocked = OpenSlots();
        Available = unlocked;
    }

    int OpenSlots()
    {
        LevelConfig level = GameManager.Instance.levelConfig;
        int open = 0;
        int count = Mathf.Min(level.drones.Length, FleetSize);
        for (int i = 0; i < count; i++)
        {
            FleetSlot slot = level.drones[i];
            if (slot.cities <= 0 || CitiesAtLevel(slot.level) >= slot.cities)
                open++;
        }
        return open;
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

    public DroneController Spawn(RouteData route, DroneConfig config)
    {
        DroneController drone = Instantiate(prefab, route.points[0], Quaternion.identity);
        drone.Begin(route, config);
        route.drone = drone;
        return drone;
    }

    public void OnCityLevelChanged()
    {
        int target = OpenSlots();
        int grant = target - unlocked;
        if (grant <= 0)
            return;

        unlocked = target;
        Available += grant;
        AudioManager.Success();
        Debug.Log("Nou dron disponible");

    }

    int CitiesAtLevel(int cityLevel)
    {
        int ready = 0;
        CityController[] cities = FindObjectsOfType<CityController>();
        for (int i = 0; i < cities.Length; i++)
        {
            if (cities[i].level >= cityLevel)
                ready++;
        }
        return ready;
    }

    public void Crash(DroneController a, DroneController b)
    { 
        if (a.Crashing || b.Crashing)
            return;

        float seconds = a.droneConfig.repairSeconds;
        a.MarkCrashing();
        b.MarkCrashing();
        RouteManager.Instance.RemoveRouteOf(a);
        RouteManager.Instance.RemoveRouteOf(b);
        AudioManager.Crash();
        StartCoroutine(CrashRoutine(a, seconds));
        StartCoroutine(CrashRoutine(b, seconds));
        Debug.Log("Col·lisió");
    }

    IEnumerator CrashRoutine(DroneController drone, float repairSeconds)
    {
        if (drone != null)
            yield return drone.StartCoroutine(drone.PlayCrashAnimation());
        if (drone != null)
            Destroy(drone.gameObject);
        yield return RepairOne(repairSeconds);
    }


    public void BatteryFail(DroneController drone)
    {
        if (drone == null || drone.Crashing)
            return;

        StartCoroutine(BatteryFailRoutine(drone));
    }

    IEnumerator BatteryFailRoutine(DroneController drone)
    {
        float repairSeconds = drone.droneConfig.repairSeconds;
        RouteManager.Instance.RemoveRouteOf(drone);
        AudioManager.Crash();
        if (drone != null)
            yield return drone.StartCoroutine(drone.PlayCrashAnimation());
        if (drone != null) 
            Destroy(drone.gameObject);
        yield return RepairOne(repairSeconds);
        Debug.Log("Dron sense bateria");
    }  
     
    IEnumerator RepairOne(float seconds)
    {
        Repairing++;
        yield return new WaitForSeconds(seconds);
        Repairing--;
        Release();
        if (Repairing == 0)
            AudioManager.Success();
        Debug.Log("Dron reparat");
    }

}