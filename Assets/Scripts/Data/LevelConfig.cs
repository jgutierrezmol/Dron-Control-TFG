using UnityEngine;

[CreateAssetMenu(fileName = "LevelConfig", menuName = "Dron Control/Level Config")]
public class LevelConfig : ScriptableObject
{
    public float levelDurationSeconds = 480f;
    public int lastSeconds = 10;
    public AudioClip music;

    [Header("Dron")]
    public DroneConfig droneConfig;

    [Header("Puntuació segons temps restant")]
    public float fiveDronesAt = 0.5f;
    public float fourDronesAt = 0.35f;
    public float threeDronesAt = 0.2f;
    public float twoDronesAt = 0.1f;

    //permet configurar les condicions de desbloqueig per cada mapa. Cities i level = 0 --> actiu desde l'inici. Cities = 1 i level = 2 --> actiu quan una ciutat arribi al nivell 2
    [System.Serializable]
    public struct FleetSlot
    {
        public int cities; 
        public int level;
    }
    [Header("Flota")]
    public FleetSlot[] drones = new FleetSlot[4];

    [Header("Producció")]
    public int maxStock = 3;
    public float stockRegenSeconds = 4f;

    [Header("Ciutats")]
    public int targetCityLevel = 3;

    [Header("Quantitat de recursos per nivell")]
    public int[] grainPerLevel = { 4, 6, 8 };
    public int[] coalPerLevel = { 4, 6, 8 };
}