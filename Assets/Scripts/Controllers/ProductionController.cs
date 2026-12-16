using TMPro;
using UnityEngine;

public enum ResourceKind
{
    Grain,
    Coal
    //Manufactured // Mapa 2
}

public class ProductionController : MonoBehaviour
{
    [SerializeField] ResourceKind resource;
    [SerializeField] SpriteRenderer stockIcon;
    [SerializeField] TextMeshPro stockCount;

    public ResourceKind Resource => resource;

    [SerializeField] int stock;
    float regenTimer;

    public int Stock => stock;
    void Start()
    {
        stock = GameManager.Instance.LevelConfig.MaxStock;
        regenTimer = 0f;
        RefreshBadge();
    }

    void Update()
    {
        int maxStock = GameManager.Instance.LevelConfig.MaxStock;
        if (stock >= maxStock)
        {
            regenTimer = 0f;
            return;
        }

        regenTimer += Time.deltaTime;
        if (regenTimer >= GameManager.Instance.LevelConfig.StockRegenSeconds)
        {
            regenTimer = 0f;
            stock++;
            RefreshBadge();
        }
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

        int maxStock = GameManager.Instance.LevelConfig.MaxStock;
        stockCount.text = stock + "/" + maxStock;
        
    }
}