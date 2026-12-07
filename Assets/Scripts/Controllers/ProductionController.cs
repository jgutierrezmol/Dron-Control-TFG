using TMPro;
using UnityEngine;

public enum ResourceKind
{
    Grain,
    Coal,
    Manufactured
}

public class ProductionController : MonoBehaviour
{
    public string pointId;
    public ResourceKind resource;
    public SpriteRenderer stockIcon;
    public TextMeshPro stockCount;

    [SerializeField] int stock;
    float regenTimer;

    public int Stock => stock;
    void Start()
    {
        stock = GameManager.Instance.levelConfig.maxStock;
        regenTimer = 0f;
        RefreshBadge();
    }

    void Update()
    {
        int maxStock = GameManager.Instance.levelConfig.maxStock;
        if (stock >= maxStock)
        {
            regenTimer = 0f;
            return;
        }

        regenTimer += Time.deltaTime;
        if (regenTimer >= GameManager.Instance.levelConfig.stockRegenSeconds)
        {
            regenTimer = 0f;
            stock++;
        }

        RefreshBadge();
    }

    public bool TryTake()
    {
        if (stock <= 0)
            return false;

        stock--;
        RefreshBadge();
        return true;
    }

    void RefreshBadge()
    {
        if (stockCount == null)
            return;

        int maxStock = GameManager.Instance.levelConfig.maxStock;
        stockCount.text = stock + "/" + maxStock;
        
    }
}