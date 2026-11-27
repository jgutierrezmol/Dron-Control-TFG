using UnityEngine;
using UnityEngine.EventSystems;

public class DroneController : MonoBehaviour
{
    public DroneConfig droneConfig;
    public Sprite idleSprite;
    public Sprite movingSprite;
    public Sprite selectedSprite;
    public Sprite rechargingSprite;
    public Sprite damagedSprite;

    RouteData route;
    Rigidbody2D body;
    SpriteRenderer spriteRenderer;
    int index;
    int direction = 1;
    [SerializeField] float battery;
    float speed;
    float waitTimer;
    bool waiting;
    bool stoppedByPlayer;
    bool outOfBattery;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Begin(RouteData data)
    {
        route = data;
        index = 0;
        direction = 1;
        battery = droneConfig.batteryCapacity;
        speed = OutboundSpeed();
        waiting = false;
        stoppedByPlayer = false;
        outOfBattery = false;
        transform.position = data.points[0];
        body.position = data.points[0];
        SetSprite(movingSprite);
    }

    void Update()
    {
        if (route == null)
            return;

        if (waiting)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                waiting = false;
                battery = droneConfig.batteryCapacity;
                if (!stoppedByPlayer)
                    SetSprite(movingSprite);
            }
        }

        if (Input.GetMouseButtonDown(0) && !PointerOverUi() && ClickedThisDrone())
        {
            if (!outOfBattery)
                stoppedByPlayer = !stoppedByPlayer;

            if (stoppedByPlayer)
                SetSprite(selectedSprite);
            else if (waiting)
                SetSprite(rechargingSprite);
            else
                SetSprite(movingSprite);
        }
    }

    void FixedUpdate()
    {
        if (route == null || waiting || stoppedByPlayer || outOfBattery)
            return;

        int next = index + direction;
        Vector3 target = route.points[next];
        Vector3 current = body.position;
        float distance = Vector2.Distance(current, target);
        float step = speed * Time.fixedDeltaTime;

        if (step >= distance)
        {
            body.MovePosition(target);
            battery -= distance * droneConfig.batteryCostPerUnit;
            Arrive(next);
        }
        else
        {
            Vector3 move = ((target - current).normalized) * step;
            move.z = 0f;
            body.MovePosition(current + move);
            battery -= step * droneConfig.batteryCostPerUnit;
        }

        if (battery < 0f)
        {
            outOfBattery = true;
            SetSprite(damagedSprite);
        }
    }

    void Arrive(int pointIndex)
    {
        index = pointIndex;

        if (index == route.points.Count - 1)
        {
            direction = -1;
            speed = droneConfig.speed;
        }
        else if (index == 0)
        {
            direction = 1;
            speed = OutboundSpeed();
        }

        bool endpoint = index == 0 || index == route.points.Count - 1;
        if (route.recharges[index] || endpoint)
        {
            waiting = true;
            waitTimer = droneConfig.rechargeSeconds;
            SetSprite(rechargingSprite);
        }
    }

    float OutboundSpeed()
    {
        CityMarker[] cities = FindObjectsOfType<CityMarker>();
        foreach (CityMarker city in cities)
        {
            if (city != route.destination && route.destination.level < city.level)
                return droneConfig.speed * droneConfig.deliverySpeedBonus;
        }

        return droneConfig.speed;
    }

    bool ClickedThisDrone()
    {
        Vector3 screen = Input.mousePosition;
        screen.z = -Camera.main.transform.position.z;
        Vector3 world = Camera.main.ScreenToWorldPoint(screen);
        world.z = 0f;
        return Vector2.Distance(world, transform.position) <= 0.71f;
    }

    bool PointerOverUi()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    void SetSprite(Sprite sprite)
    {
        spriteRenderer.sprite = sprite;
    }
}