using TMPro;
using UnityEngine;
using System.Collections.Generic;
using static LevelConfig;

public class CityController : MonoBehaviour
{

    static readonly List<CityController> gameCities = new List<CityController>();

    public static IReadOnlyList<CityController> GameCities => gameCities;

    [SerializeField] int level = 1;

    public int Level => level;

    [Header("Muntatge (prefab o fill de l'escena)")]
    [SerializeField] GameObject level1Visual;
    [SerializeField] GameObject level2Visual;
    [SerializeField] GameObject level3Visual;

    [Header("Indicadors")]
    [SerializeField] SpriteRenderer grainIcon;
    [SerializeField] TextMeshPro grainCount;
    [SerializeField] SpriteRenderer coalIcon;
    [SerializeField] TextMeshPro coalCount;

    [SerializeField] int grain;
    [SerializeField] int coal;

    SpriteRenderer spriteRenderer;
    bool ready;

    public int Grain => grain;
    public int Coal => coal;

    public bool IsComplete { get; private set; }

    void Start() 
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        level1Visual = Place(level1Visual);
        level2Visual = Place(level2Visual);
        level3Visual = Place(level3Visual);
        ready = true;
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
        if (visual == null || visual.scene.IsValid())
            return visual;

        GameObject instance = Instantiate(visual, transform);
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
        else
            return;

        LevelConfig levelConfig = GameManager.Instance.LevelConfig;
        CityQuota demand = levelConfig.Demand(level);
        if (grain >= demand.Grain && coal >= demand.Coal)
        {
            if (level < levelConfig.MaxCityLevel)
            {
                level++;
                grain = 0;
                coal = 0;
                ApplySprite();
                AudioManager.Success();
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
            int target = TargetLevel();
            if (level2Visual != null)
                level2Visual.SetActive(target >= 1 && level > 1 && level < target);
            if (level3Visual != null)
                level3Visual.SetActive(target >= 1 && level >= target);
            if (spriteRenderer != null)
                spriteRenderer.enabled = false;
        }

        RefreshBadges();
    }

    void RefreshBadges()
    {
        if (!ready)
            return;

        CityQuota demand = GameManager.Instance.LevelConfig.Demand(level);
        SetIndicator(grainIcon, grainCount, (demand.Grain - grain).ToString(), demand.Grain - grain > 0);
        SetIndicator(coalIcon, coalCount, (demand.Coal - coal).ToString(), demand.Coal - coal > 0);
        
        FitCollider(ActiveVisual());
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

    GameObject ActiveVisual()
    {
        if (level <= 1)
            return level1Visual;
        if (level < TargetLevel())
            return level2Visual;
        return level3Visual;
    }

    int TargetLevel()
    {
        return GameManager.Instance.LevelConfig.MaxCityLevel;
    }
    
    void FitCollider(GameObject visual)
    {
        if (visual == null)
            return;

        SpriteRenderer[] renderers = visual.GetComponentsInChildren<SpriteRenderer>();
        bool hasBounds = false;
        Bounds world = new Bounds();
        for (int i = 0; i < renderers.Length; i++)
        {
            if (!renderers[i].enabled || renderers[i].sprite == null)
                continue;
            if (!hasBounds)
            {
                world = renderers[i].bounds;
                hasBounds = true;
            }
            else
            {
                world.Encapsulate(renderers[i].bounds);
            }
        }

        if (!hasBounds)
            return;

        if (grainIcon != null && grainIcon.gameObject.activeInHierarchy && grainIcon.sprite != null)
            world.Encapsulate(grainIcon.bounds);
        if (coalIcon != null && coalIcon.gameObject.activeInHierarchy && coalIcon.sprite != null)
            world.Encapsulate(coalIcon.bounds);

        Vector3 scale = transform.lossyScale;
        float scaleX = Mathf.Approximately(scale.x, 0f) ? 1f : Mathf.Abs(scale.x);
        float scaleY = Mathf.Approximately(scale.y, 0f) ? 1f : Mathf.Abs(scale.y);
        Vector2 center = transform.InverseTransformPoint(world.center);
        Vector2 size = new Vector2(world.size.x / scaleX, world.size.y / scaleY);

        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box != null)
        {
            box.offset = center;
            box.size = size;
            return;
        }

        CircleCollider2D circle = GetComponent<CircleCollider2D>();
        if (circle == null)
            return;

        circle.offset = center;
        circle.radius = 0.5f * Mathf.Max(size.x, size.y);

    }
}