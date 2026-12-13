using UnityEngine;

[CreateAssetMenu(fileName = "LevelConfig", menuName = "Dron Control/Level Config")]
public class LevelConfig : ScriptableObject
{
    public float levelDurationSeconds = 480f;
    public AudioClip music;

    [Header("Puntuació segons temps restant")]
    public float fiveDronesAt = 0.5f;
    public float fourDronesAt = 0.35f;
    public float threeDronesAt = 0.2f;
    public float twoDronesAt = 0.1f;

    [Header("Flota")]
    public int startingDrones = 2;
    public int droneUnlockCityLevel = 2;

    [Header("Producció")]
    public int maxStock = 3;
    public float stockRegenSeconds = 4f;

    [Header("Quantitat de recursos per nivell")]
    public int[] grainPerLevel = { 4, 6, 8 };
    public int[] coalPerLevel = { 4, 6, 8 };
}