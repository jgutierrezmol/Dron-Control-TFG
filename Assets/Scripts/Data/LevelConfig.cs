using UnityEngine;

[CreateAssetMenu(fileName = "LevelConfig", menuName = "Dron Control/Level Config")]
public class LevelConfig : ScriptableObject
{
    //permet configurar les condicions de desbloqueig per cada mapa. Cities i level = 0 --> actiu desde l'inici. Cities = 1 i level = 2 --> actiu quan una ciutat arribi al nivell 2
    [System.Serializable]
    public struct FleetSlot
    {
        [SerializeField] int cities;
        [SerializeField] int level;

        public int Cities => cities;
        public int Level => level;
    }

    //permet configurar les necessitats de les ciutats per a la pujada de nivell
    [System.Serializable]
    public struct CityQuota
    {
        [SerializeField] int grain;
        [SerializeField] int coal;

        public CityQuota(int grain, int coal)
        {
            this.grain = grain;
            this.coal = coal;
        }

        public int Grain => grain;
        public int Coal => coal;
    }

    [SerializeField] float levelDurationSeconds = 480f;
    [SerializeField] int lastSeconds = 10;
    [SerializeField] AudioClip music;

    [Header("Dron")]
    [SerializeField] DroneConfig droneConfig;

    [Header("Puntuació segons % temps restant")]
    [SerializeField] float[] scoreTimes = new float[4];

    [Header("Flota")]
    [SerializeField] FleetSlot[] drones = new FleetSlot[4];

    [Header("Producció")]
    [SerializeField] int maxStock = 3;
    [SerializeField] float stockRegenSeconds = 4f;

    [Header("Ciutats i demandes per nivell")]
    [SerializeField] CityQuota[] cityDemands =
    {
        new CityQuota(4, 4),
        new CityQuota(6, 6),
        new CityQuota(8, 8),
    };

    public float LevelDurationSeconds => levelDurationSeconds;
    public int LastSeconds => lastSeconds;
    public AudioClip Music => music;
    public DroneConfig DroneConfig => droneConfig;
    public float[] ScoreTimes => scoreTimes;
    public FleetSlot[] Drones => drones;
    public int MaxStock => maxStock;
    public float StockRegenSeconds => stockRegenSeconds;

    public int MaxCityLevel => cityDemands.Length;

    public CityQuota Demand(int cityLevel)
    {
        return cityDemands[cityLevel - 1];
    }
}
