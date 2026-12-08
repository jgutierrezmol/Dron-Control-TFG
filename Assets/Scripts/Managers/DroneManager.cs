using System.Collections;
using UnityEngine;

public class DroneManager : MonoBehaviour
{
    public DroneController prefab;

    public static DroneManager Instance { get; private set; }

    public int Repairing { get; private set; }

    public int Available { get; private set; }
    bool unlockedThird;
    bool unlockedFourth;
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

    public void OnCityLevelChanged()
    {
        int ready = 0;
        CityController[] cities = FindObjectsOfType<CityController>();
        for (int i = 0; i < cities.Length; i++)
        {
            if (cities[i].level >= GameManager.Instance.levelConfig.droneUnlockCityLevel)
                ready++;
        }

        if (!unlockedThird && ready >= 1)
        {
            unlockedThird = true;
            Available++;
            AudioManager.Unlock();
            Debug.Log("Tercer dron disponible");
        }

        if (!unlockedFourth && ready >= 2)
        {
            unlockedFourth = true;
            Available++;
            AudioManager.Unlock();
            Debug.Log("Quart dron disponible");
        }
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
        Destroy(a.gameObject);
        Destroy(b.gameObject);
        StartCoroutine(RepairOne(seconds));
        StartCoroutine(RepairOne(seconds));
        AudioManager.Crash();
        AudioManager.RepairStart();
        Debug.Log("Col·lisió");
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
        drone.MarkCrashing();
        RouteManager.Instance.RemoveRouteOf(drone);
        Repairing++;
        AudioManager.RepairStart();
        yield return new WaitForSeconds(1f);
        if (drone != null)
            Destroy(drone.gameObject);
        yield return new WaitForSeconds(repairSeconds);
        Repairing--;
        Release();
        if (Repairing == 0)
            AudioManager.RepairEnd();
        Debug.Log("Dron sense bateria");
    }

    IEnumerator RepairOne(float seconds)
    {
        Repairing++;
        yield return new WaitForSeconds(seconds);
        Repairing--;
        Release();
        if (Repairing == 0)
            AudioManager.RepairEnd();
        Debug.Log("Dron reparat");
    }

}