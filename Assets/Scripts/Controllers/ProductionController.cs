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

    [SerializeField] int stock;
    float regenTimer;
    
    public int Stock => stock;
    void Start()
    {
        stock = GameManager.Instance.levelConfig.maxStock;
        regenTimer = 0f;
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
    }

    public bool TryTake()
    {
        if (stock <= 0)
            return false;

        stock--;
        return true;
    }
}