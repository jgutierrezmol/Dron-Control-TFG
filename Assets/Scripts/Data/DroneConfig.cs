using UnityEngine;

[CreateAssetMenu(fileName = "DroneConfig", menuName = "Dron Control/Drone Config")]
public class DroneConfig : ScriptableObject
{
    [Header("Velocitat")]
    [SerializeField] float speed = 3f;
    [SerializeField] float deliverySpeedBonus = 1.25f;

    [Header("Bateria")]
    [SerializeField] float batteryCapacity = 100f;
    [SerializeField] float batteryCostPerUnit = 8f;
    [SerializeField] float rechargeSeconds = 1.5f;

    [Header("Col·lisió")]
    [SerializeField] float repairSeconds = 8f;

    [Header("Càrrega")]
    [SerializeField] float loadUnloadSeconds = 1.5f;

    public float Speed => speed;
    public float DeliverySpeedBonus => deliverySpeedBonus;
    public float BatteryCapacity => batteryCapacity;
    public float BatteryCostPerUnit => batteryCostPerUnit;
    public float RechargeSeconds => rechargeSeconds;
    public float RepairSeconds => repairSeconds;
    public float LoadUnloadSeconds => loadUnloadSeconds;
}
