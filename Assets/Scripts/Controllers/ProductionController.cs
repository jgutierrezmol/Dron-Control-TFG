using TMPro;
using UnityEngine;

public enum ResourceKind
{
    Grain,
    Coal
}

public class ProductionController : MonoBehaviour
{
    [SerializeField] ResourceKind resource;
    [SerializeField] TextMeshPro stockCount;

    public ResourceKind Resource => resource;

    float regenTimer;

    public int Stock { get; private set; }

    void Start()
    {
        Stock = GameManager.Instance.LevelConfig.MaxStock;
        regenTimer = 0f;
        RefreshBadge();
    }

    void Update()
    {
        int maxStock = GameManager.Instance.LevelConfig.MaxStock;
        if (Stock >= maxStock)
        {
            regenTimer = 0f;
            return;
        }

        regenTimer += Time.deltaTime;
        if (regenTimer >= GameManager.Instance.LevelConfig.StockRegenSeconds)
        {
            regenTimer = 0f;
            Stock++;
            RefreshBadge();
        }
    }

    public bool TryTake()
    {
        if (Stock <= 0)
            return false;

        Stock--;
        RefreshBadge();
        return true;
    }

    void RefreshBadge()
    {
        if (stockCount == null)
            return;

        int maxStock = GameManager.Instance.LevelConfig.MaxStock;
        stockCount.text = Stock + "/" + maxStock;
        
    }
}