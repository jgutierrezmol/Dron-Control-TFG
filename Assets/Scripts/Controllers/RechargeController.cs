using UnityEngine;

public class RechargeController : MonoBehaviour
{
    public string pointId = "recharge";
    public Sprite emptySprite;
    public Sprite occupiedSprite;

    SpriteRenderer spriteRenderer;
    int drones;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        Apply();
    }

    public void SetOccupied(bool occupied)
    {
        drones += occupied ? 1 : -1;
        if (drones < 0)
            drones = 0;
        Apply();
    }

    void Apply()
    {
        if (spriteRenderer == null)
            return;

        Sprite sprite = drones > 0 ? occupiedSprite : emptySprite;
        if (sprite != null)
            spriteRenderer.sprite = sprite;
    }
}