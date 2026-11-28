using UnityEngine;

public class DroneWarning : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        DroneController otherDrone = other.GetComponent<DroneController>();
        if (otherDrone == null)
            return;

        DroneController self = GetComponentInParent<DroneController>();
        if (self == null || self == otherDrone || self.Crashing || otherDrone.Crashing)
            return;

        Debug.Log("Alerta de proximidad");
        if (self.GetInstanceID() < otherDrone.GetInstanceID())
            AudioManager.Alarm();
    }
}