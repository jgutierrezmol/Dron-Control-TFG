using UnityEngine;

[CreateAssetMenu(fileName = "DemandConfig", menuName = "Dron Control/Demand Config")]
public class DemandConfig : ScriptableObject
{
    public int[] grainPerLevel = { 4, 6, 8 };
    public int[] coalPerLevel = { 4, 6, 8 };
}