using TMPro;
using UnityEngine;

public class CityController : MonoBehaviour
{
    public string pointId;
    public int level = 1;

    [Header("Muntatge (prefab o fill de l'escena)")]
    public GameObject level1Visual;
    public GameObject level2Visual;
    public GameObject level3Visual;

    [Header("Indicadors")]
    public SpriteRenderer grainIcon;
    public TextMeshPro grainCount;
    public SpriteRenderer coalIcon;
    public TextMeshPro coalCount;

    [SerializeField] int grain;
    [SerializeField] int coal;

    SpriteRenderer spriteRenderer;
    bool ready;

    public int Grain => grain;
    public int Coal => coal;

    public int GrainNeed => GameManager.Instance.levelConfig.grainPerLevel[level - 1];
    public int CoalNeed => GameManager.Instance.levelConfig.coalPerLevel[level - 1];

    public bool IsComplete { get; private set; }

    void Start() 
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        level1Visual = Place(level1Visual);
        level2Visual = Place(level2Visual);
        level3Visual = Place(level3Visual);
        StripColliders(level1Visual);
        StripColliders(level2Visual);
        StripColliders(level3Visual);
        ready = true;
        ApplySprite();
    }

    void OnValidate()
    {
        int target = TargetLevel();
        if (target >= 1)
            level = Mathf.Clamp(level, 1, target);
        if (!ready)
            return;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += ApplyFromInspector;
#endif
    }

#if UNITY_EDITOR
    void ApplyFromInspector()
    {
        if (this == null || !ready)
            return;
        ApplySprite();
    }
#endif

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

        LevelConfig levelConfig = GameManager.Instance.levelConfig;
        int index = level - 1;
        if (grain >= levelConfig.grainPerLevel[index] && coal >= levelConfig.coalPerLevel[index])
        {
            if (level < levelConfig.targetCityLevel)
            {
                level++;
                grain = 0;
                coal = 0;
                ApplySprite();
                Debug.Log(pointId + " puja a nivell " + level);
                AudioManager.Success();
                DroneManager.Instance.OnCityLevelChanged();
            }
            else
            {
                IsComplete = true;
                Debug.Log(pointId + " ha finalitzat el nivell " + level);
            }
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
            FitCollider(ActiveVisual());
        }

        RefreshBadges();
    }

    void RefreshBadges()
    {
        if (!ready)
            return;

        SetIndicator(grainIcon, grainCount, (GrainNeed - grain).ToString() , GrainNeed - grain > 0);
        SetIndicator(coalIcon, coalCount, (CoalNeed - coal).ToString() , CoalNeed - coal > 0);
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
        LevelConfig config = GameManager.Instance != null ? GameManager.Instance.levelConfig : null;
        if (config == null)
        {
            GameManager manager = FindObjectOfType<GameManager>();
            if (manager != null)
                config = manager.levelConfig;
        }

        return config != null ? config.targetCityLevel : 0;
    }

    void StripColliders(GameObject visual)
    {
        if (visual == null)
            return;

        Collider2D[] colliders = visual.GetComponentsInChildren<Collider2D>(true);
        for (int i = 0; i < colliders.Length; i++)
            colliders[i].enabled = false;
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