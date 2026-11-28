using UnityEngine;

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

    public Sprite carryingSprite;

    enum WaitKind
    {
        None,
        Recharge,
        Load,
        Unload
    }

    WaitKind waitKind = WaitKind.None;
    ResourceKind cargo;
    bool carrying;
    bool tookStock;
    bool waitingForStock;
    float rechargeTimer;
    
    bool crashing;

    public bool Crashing => crashing;

    public float Battery => battery;
    public bool IsStopped => stoppedByPlayer;

    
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
        carrying = false;
        tookStock = false;
        waitingForStock = false;
        waitKind = WaitKind.None;
        transform.position = data.points[0];
        body.position = data.points[0];
        BeginProductionStop();
    }

    void Update()
    {
        if (route == null)
            return;

        if (waitingForStock && !stoppedByPlayer)
        {
            rechargeTimer -= Time.deltaTime;
            if (rechargeTimer <= 0f)
                battery = droneConfig.batteryCapacity;

            if (route.origin.TryTake())
            {
                tookStock = true;
                waitingForStock = false;
                StartWait(WaitKind.Load);
            }
        }
        else if (waiting && !stoppedByPlayer)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
                FinishWait();
        }

        if (outOfBattery)
            return;

    }

    void FixedUpdate()
    {
        if (route == null || waiting || waitingForStock || stoppedByPlayer || outOfBattery)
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
            direction = -1;
        else if (index == 0)
            direction = 1;

        if (index == 0)
        {
            BeginProductionStop();
            return;
        }

        if (index == route.points.Count - 1)
        {
            StartWait(WaitKind.Unload);
            return;
        }

        if (route.recharges[index])
            StartWait(WaitKind.Recharge);
    }

    void BeginProductionStop()
    {
        tookStock = false;
        waitingForStock = false;

        if (!carrying && route.origin.TryTake())
        {
            tookStock = true;
            StartWait(WaitKind.Load);
            return;
        }

        if (!carrying)
        {
            waitingForStock = true;
            rechargeTimer = droneConfig.rechargeSeconds;
            RefreshSprite();
            return;
        }

        StartWait(WaitKind.Recharge);
    }

    void StartWait(WaitKind kind)
    {
        waitKind = kind;
        waiting = true;
        waitTimer = kind == WaitKind.Recharge
            ? droneConfig.rechargeSeconds
            : droneConfig.loadUnloadSeconds;
        RefreshSprite();

        if (kind == WaitKind.Load)
            AudioManager.Load();
        else if (kind == WaitKind.Unload)
            AudioManager.Unload();
        else
            AudioManager.Recharge();
    }

    void FinishWait()
    {
        waiting = false;
        battery = droneConfig.batteryCapacity;

        if (waitKind == WaitKind.Load)
        {
            carrying = true;
            cargo = route.origin.resource;
            speed = OutboundSpeed();
        }
        else if (waitKind == WaitKind.Unload)
        {
            if (carrying)
                route.destination.Receive(cargo);
            carrying = false;
            speed = droneConfig.speed;
        }

        tookStock = false;
        waitKind = WaitKind.None;
        RefreshSprite();
    }

    void RefreshSprite()
    {
        if (outOfBattery)
            SetSprite(damagedSprite);
        else if (stoppedByPlayer)
            SetSprite(selectedSprite);
        else if (waitingForStock)
            SetSprite(idleSprite);
        else if (waiting)
            SetSprite(rechargingSprite);
        else if (carrying)
            SetSprite(carryingSprite);
        else
            SetSprite(movingSprite);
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

    void SetSprite(Sprite sprite)
    {
        spriteRenderer.sprite = sprite;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (crashing)
            return;

        DroneController otherDrone = other.GetComponent<DroneController>();
        if (otherDrone == null || otherDrone == this || otherDrone.Crashing)
            return;

        Collider2D mine = GetComponent<Collider2D>();
        ColliderDistance2D gap = mine.Distance(other);
        if (!gap.isOverlapped)
            return;

        DroneManager.Instance.Crash(this, otherDrone);
    }
    public void MarkCrashing()
    {
        crashing = true;
    }
    public void ToggleStop()
    {
        if (outOfBattery || crashing)
            return;

        stoppedByPlayer = !stoppedByPlayer;

        if (stoppedByPlayer)
            AudioManager.StopDrone();
        else
            AudioManager.StartDrone();

        body.WakeUp();
        RefreshSprite();
    }

    public string Status()
    {
        if (stoppedByPlayer)
            return "Aturat";
        if (waitingForStock)
            return "Esperant estoc";
        if (waiting && waitKind == WaitKind.Load)
            return "Carregant";
        if (waiting && waitKind == WaitKind.Unload)
            return "Descarregant";
        if (waiting)
            return "Recarregant";
        if (carrying)
            return "En vol amb càrrega";
        return "En vol";
    }

}