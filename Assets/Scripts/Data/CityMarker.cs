using UnityEngine;

public class CityMarker : MonoBehaviour
{
    public string pointId;
    public int level = 1;
    public Sprite level1Sprite;
    public Sprite level2Sprite;
    public Sprite level3Sprite;

    [SerializeField] int grain;
    [SerializeField] int coal;

    SpriteRenderer spriteRenderer;

    public int Grain => grain;
    public int Coal => coal;

    public int GrainNeed => GameManager.Instance.demandConfig.grainPerLevel[level - 1];
    public int CoalNeed => GameManager.Instance.demandConfig.coalPerLevel[level - 1];

    public bool IsComplete { get; private set; }

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        ApplySprite();
    }

    public void Receive(ResourceKind kind)
    {
        if (IsComplete)
            return;

        if (kind == ResourceKind.Grain)
            grain++;
        else if (kind == ResourceKind.Coal)
            coal++;
        else
            return;

        DemandConfig demand = GameManager.Instance.demandConfig;
        int index = level - 1;
        if (grain >= demand.grainPerLevel[index] && coal >= demand.coalPerLevel[index])
        {
            if (level < 3)
            {
                level++;
                grain = 0;
                coal = 0;
                ApplySprite();
                Debug.Log(pointId + " sube a nivel " + level);
                AudioManager.LevelUp();
                DroneManager.Instance.OnCityLevelChanged();
            }
            else
            {
                IsComplete = true;
                Debug.Log(pointId + " ha completado el nivel 3");
            }
        }
    }

    void ApplySprite()
    {
        if (level <= 1)
            spriteRenderer.sprite = level1Sprite;
        else if (level == 2)
            spriteRenderer.sprite = level2Sprite;
        else
            spriteRenderer.sprite = level3Sprite;
    }
}