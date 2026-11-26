using UnityEngine;

[CreateAssetMenu(fileName = "DroneConfig", menuName = "Dron Control/Drone Config")]
public class DroneConfig : ScriptableObject
{
    public float speed = 3f;
    public float deliverySpeedBonus = 1.25f;
    public float batteryCapacity = 100f;
    public float batteryCostPerUnit = 8f;
    public float warningRadius = 1.2f;
    public float collisionRadius = 0.4f;
    public float loadUnloadSeconds = 1f;
    public float rechargeSeconds = 1f;
    public float repairSeconds = 8f;
    public int cargoCapacity = 1;
}