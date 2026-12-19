using TMPro;
using UnityEngine;
using System.Collections.Generic;

public class CityController : MonoBehaviour
{

    static readonly List<CityController> gameCities = new List<CityController>();

    public static IReadOnlyList<CityController> GameCities => gameCities;

    [SerializeField] int level = 1;

    public int Level => level;

    [Header("Prefab ciutats")]
    [SerializeField] GameObject level1Visual;
    [SerializeField] GameObject level2Visual;
    [SerializeField] GameObject level3Visual;

    [Header("Gra")]
    [SerializeField] SpriteRenderer grainIcon;
    [SerializeField] TextMeshPro grainCount;
    [SerializeField] int grain;

    [Header("Carbó")]
    [SerializeField] SpriteRenderer coalIcon;
    [SerializeField] TextMeshPro coalCount;
    [SerializeField] int coal;


    public bool IsComplete { get; private set; }

    void Start() 
    {
        level1Visual = Place(level1Visual);
        level2Visual = Place(level2Visual);
        level3Visual = Place(level3Visual);
        ApplySprite();
    }

    void OnEnable()
    {
        gameCities.Add(this);
    }

    void OnDisable()
    {
        gameCities.Remove(this);
    }

    GameObject Place(GameObject visual)
    {
        if (visual == null)
            return visual;

        var instance = Instantiate(visual, transform);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        return instance;
    }

    public void Receive(ResourceKind kind)
    {
        if (IsComplete)
            return;

        if (kind == ResourceKind.Grain)
            grain++;
        else if (kind == ResourceKind.Coal)
            coal++;

        LevelConfig levelConfig = GameManager.Instance.LevelConfig;
        LevelConfig.CityQuota demand = levelConfig.Demand(level);
        if (grain >= demand.Grain && coal >= demand.Coal)
        {
            if (level < levelConfig.MaxCityLevel)
            {
                level++;
                grain = 0;
                coal = 0;
                ApplySprite();
                AudioManager.Instance.Success();
                DroneManager.Instance.OnCityLevelChanged();
            }
            else
                IsComplete = true;
        }

        RefreshBadges();
    }

    void ApplySprite()
    {
        if (level1Visual != null || level2Visual != null || level3Visual != null)
        {
            if (level1Visual != null)
                level1Visual.SetActive(level <= 1);
            if (level2Visual != null)
                level2Visual.SetActive(level == 2);
            if (level3Visual != null)
                level3Visual.SetActive(level >= 3);
        }

        RefreshBadges();
    }

    void RefreshBadges()
    {
        LevelConfig.CityQuota demand = GameManager.Instance.LevelConfig.Demand(level);
        SetIndicator(grainIcon, grainCount, (demand.Grain - grain).ToString(), demand.Grain - grain > 0);
        SetIndicator(coalIcon, coalCount, (demand.Coal - coal).ToString(), demand.Coal - coal > 0);
    }

    void SetIndicator(SpriteRenderer icon, TextMeshPro label, string value, bool visible)
    {
        if (label != null)
        {
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Overflow;
            label.text = value;
        }

        Transform piece = icon != null ? icon.transform : label != null ? label.transform : null;
        if (piece == null)
            return;

        GameObject root = piece.parent != null && piece.parent != transform
            ? piece.parent.gameObject
            : piece.gameObject;
        root.SetActive(visible);
    }

}