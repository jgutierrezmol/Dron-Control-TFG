using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DroneManager : MonoBehaviour
{
    [SerializeField] DroneController prefab;

    public static DroneManager Instance { get; private set; }

    public int Repairing { get; private set; }

    int unlocked;
    public int Available { get; private set; }

    public readonly List<DroneController> Drones = new List<DroneController>();
     
    void Awake()
    {
        Instance = this;
    }

    public void Configure()
    {
        unlocked = OpenSlots();
        Available = unlocked;
        InterfaceManager.Instance.RefreshFleet();
    }

    int OpenSlots()
    {
        LevelConfig config = GameManager.Instance.LevelConfig;
        int open = 0;
        for (int i = 0; i < config.Drones.Length; i++)
        {
            LevelConfig.FleetSlot slot = config.Drones[i];
            if (slot.Cities > 0 && CitiesAtLevel(slot.Level) >= slot.Cities)
                open++;
        }
        return open;
    }

    
    public void Release()
    {
        Available++;
        InterfaceManager.Instance.RefreshFleet();
    }

    public DroneController Assign(RouteData route, DroneConfig config)
    {
        if (Available <= 0)
            return null;

        Available--;
        var drone = Instantiate(prefab, route.points[0], Quaternion.identity);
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
        InterfaceManager.Instance.RefreshFleet();
        AudioManager.Instance.Success();
    }

    int CitiesAtLevel(int cityLevel)
    {
        int ready = 0;
        for (int i = 0; i < CityController.GameCities.Count; i++)
        {
            if (CityController.GameCities[i].Level >= cityLevel)
                ready++;
        }
        return ready;
    }

    public void Crash(DroneController a, DroneController b)
    { 
        if (a.Crashing || b.Crashing)
            return;

        float seconds = a.DroneConfig.RepairSeconds;
        a.MarkCrashing();
        b.MarkCrashing();
        RouteManager.Instance.RemoveRouteOf(a);
        RouteManager.Instance.RemoveRouteOf(b);
        AudioManager.Instance.Crash();
        StartCoroutine(CrashRoutine(a, seconds));
        StartCoroutine(CrashRoutine(b, seconds));
    }

    IEnumerator CrashRoutine(DroneController drone, float repairSeconds)
    {
        if (drone != null)
            yield return drone.StartCoroutine(drone.PlayCrashAnimation());
        if (drone != null)
            Destroy(drone.gameObject);
        yield return RepairOne(repairSeconds);
    }


    IEnumerator RepairOne(float seconds)
    {
        Repairing++;
        InterfaceManager.Instance.RefreshFleet();
        yield return new WaitForSeconds(seconds);
        Repairing--;
        Release();
        if (Repairing == 0)
            AudioManager.Instance.Success();
    }

}