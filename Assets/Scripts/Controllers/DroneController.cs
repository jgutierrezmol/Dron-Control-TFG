using System.Collections;
using UnityEngine;

public class DroneController : MonoBehaviour
{
    public DroneConfig droneConfig;
    public Sprite idleSprite;
    public Sprite movingSprite;
    public Sprite selectedSprite;
    public Sprite rechargingSprite;
    public Sprite damagedSprite;
    public Sprite carryingSprite;
    public Transform batteryFill;
    public GameObject droneBox;

    RouteData route;
    Rigidbody2D body;
    SpriteRenderer spriteRenderer;
    int index;
    int direction = 1;
    [SerializeField] float battery;
    float speed;
    float waitTimer;
    float batteryFullWidth;
    bool waiting;
    bool stoppedByPlayer;
    bool outOfBattery;

    public Sprite[] crashSprites;
    public float crashDuration = 0.8f;
    public Sprite[] walkSprites;
    public float walkFrameSeconds = 0.12f;
    public Vector3[] walkBoxOffsets;
    public Sprite[] idleSprites;
    public float idleFrameSeconds = 0.15f;
    public Sprite[] landingSprites;
    public float landingFrameSeconds = 0.05f;

    int walkFrame;
    float walkTimer;
    int idleFrame;
    float idleTimer;
    Vector3 boxBaseLocalPos;
    bool animatingLanding;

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
    bool waitingForStock;
    float rechargeTimer;
    
    bool crashing;
    RechargeController chargingAt;

    public bool Crashing => crashing;
    public bool OutOfBattery => outOfBattery;

    public float Battery => battery;
    public bool IsStopped => stoppedByPlayer;

    
    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (batteryFill != null)
            batteryFullWidth = batteryFill.localScale.x;
        if (droneBox != null)
            boxBaseLocalPos = droneBox.transform.localPosition;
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
        if (droneBox != null)
            droneBox.SetActive(false);
        waitingForStock = false;
        waitKind = WaitKind.None;
        animatingLanding = false;
        walkFrame = 0;
        walkTimer = 0f;
        idleFrame = 0;
        idleTimer = 0f;
        transform.position = data.points[0];
        body.position = data.points[0];
        SetGroundedSprite();
        BeginProductionStop();
        RefreshBattery();
    }

    void Update()
    {
        if (route == null || crashing)
            return;

        if (animatingLanding)
        {
            RefreshBattery();
            return;
        }

        if (waitingForStock && !stoppedByPlayer)
        {
            rechargeTimer -= Time.deltaTime;
            if (rechargeTimer <= 0f)
                battery = droneConfig.batteryCapacity;

            if (route.origin.TryTake())
            {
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

        if (IsFlying())
            AdvanceWalkAnimation();
        else if (IsIdling())
            AdvanceIdleAnimation();

        RefreshBattery();
    }

    bool IsFlying()
    {
        return !waiting && !waitingForStock && !stoppedByPlayer && !outOfBattery && !crashing && !animatingLanding;
    }

    bool IsIdling()
    {
        if (stoppedByPlayer || outOfBattery || crashing || animatingLanding)
            return false;
        return waiting && waitKind == WaitKind.Recharge;
    }

    bool IsGroundedStop()
    {
        if (animatingLanding || crashing || outOfBattery)
            return false;
        if (waitingForStock)
            return true;
        return waiting && (waitKind == WaitKind.Load || waitKind == WaitKind.Unload);
    }

    void ShowBox(bool visible)
    {
        if (droneBox == null)
            return;
        droneBox.SetActive(visible);
        if (visible)
            droneBox.transform.localPosition = boxBaseLocalPos;
    }

    void SetGroundedSprite()
    {
        if (landingSprites != null && landingSprites.Length > 0)
            SetSprite(landingSprites[landingSprites.Length - 1]);
        else
            SetSprite(idleSprite);
    }

    void AdvanceWalkAnimation()
    {
        if (walkSprites == null || walkSprites.Length == 0)
        {
            SetSprite(carrying ? carryingSprite : movingSprite);
            return;
        }

        walkTimer += Time.deltaTime;
        if (walkTimer < walkFrameSeconds)
            return;

        walkTimer -= walkFrameSeconds;
        walkFrame = (walkFrame + 1) % walkSprites.Length;
        SetSprite(walkSprites[walkFrame]);
        ApplyWalkBoxOffset();
    }

    void AdvanceIdleAnimation()
    {
        if (idleSprites == null || idleSprites.Length == 0)
        {
            SetSprite(idleSprite);
            return;
        }

        idleTimer += Time.deltaTime;
        if (idleTimer < idleFrameSeconds)
            return;

        idleTimer -= idleFrameSeconds;
        idleFrame = (idleFrame + 1) % idleSprites.Length;
        SetSprite(idleSprites[idleFrame]);
    }

    void ApplyWalkBoxOffset()
    {
        if (droneBox == null || !droneBox.activeSelf)
            return;

        Vector3 offset = Vector3.zero;
        if (walkBoxOffsets != null && walkBoxOffsets.Length > 0)
            offset = walkBoxOffsets[walkFrame % walkBoxOffsets.Length];

        droneBox.transform.localPosition = boxBaseLocalPos + offset;
    }

    void FixedUpdate()
    {
        if (route == null || waiting || waitingForStock || stoppedByPlayer || outOfBattery || crashing || animatingLanding)
            return;

        int next = index + direction;
        if (next < 0 || next >= route.points.Count)
            return;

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
            FailOutOfBattery();
    }

    void FailOutOfBattery()
    {
        if (outOfBattery || crashing)
            return;

        outOfBattery = true;
        DroneManager.Instance.BatteryFail(this);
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
            StartCoroutine(LandThenProduction());
            return;
        }

        if (index == route.points.Count - 1)
        {
            StartCoroutine(LandThenWait(WaitKind.Unload));
            return;
        }

        if (route.recharges[index])
        {
            chargingAt = StationHere();
            if (chargingAt != null)
                chargingAt.SetOccupied(true);
            StartWait(WaitKind.Recharge);
        }
    }

    IEnumerator LandThenProduction()
    {
        yield return PlayLandingSequence(false);
        BeginProductionStop();
    }

    IEnumerator LandThenWait(WaitKind kind)
    {
        yield return PlayLandingSequence(false);
        StartWait(kind);
    }

    IEnumerator PlayLandingSequence(bool takeOff)
    {
        if (landingSprites == null || landingSprites.Length == 0)
            yield break;

        animatingLanding = true;
        if (takeOff)
        {
            for (int i = landingSprites.Length - 1; i >= 0; i--)
            {
                SetSprite(landingSprites[i]);
                yield return new WaitForSeconds(landingFrameSeconds);
            }
        }
        else
        {
            for (int i = 0; i < landingSprites.Length; i++)
            {
                SetSprite(landingSprites[i]);
                yield return new WaitForSeconds(landingFrameSeconds);
            }
        }

        animatingLanding = false;
    }

    IEnumerator TakeOffThenFly()
    {
        yield return PlayLandingSequence(true);
        RefreshSprite();
        if (carrying)
            ApplyWalkBoxOffset();
    }

    RechargeController StationHere()
    {
        Collider2D[] hits = Physics2D.OverlapPointAll(transform.position);
        for (int i = 0; i < hits.Length; i++)
        {
            RechargeController station = hits[i].GetComponent<RechargeController>();
            if (station != null)
                return station;
        }

        return null;
    }

    void BeginProductionStop()
    {
        waitingForStock = false;

        if (!carrying && route.origin.TryTake())
        {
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

        if (kind == WaitKind.Load)
        {
            carrying = true;
            cargo = route.origin.resource;
            ShowBox(true);
            AudioManager.Load();
        }
        else if (kind == WaitKind.Unload)
        {
            if (carrying)
                route.destination.Receive(cargo);
            carrying = false;
            ShowBox(false);
            AudioManager.Unload();
        }
        else
            AudioManager.Recharge();

        RefreshSprite();
    }

    void FinishWait()
    {
        if (animatingLanding)
            return;

        WaitKind done = waitKind;

        if (done == WaitKind.Recharge && chargingAt != null)
        {
            chargingAt.SetOccupied(false);
            chargingAt = null;
        }

        waiting = false;
        battery = droneConfig.batteryCapacity;

        if (done == WaitKind.Load)
            speed = OutboundSpeed();
        else if (done == WaitKind.Unload)
            speed = droneConfig.speed;

        waitKind = WaitKind.None;

        if (done == WaitKind.Recharge)
        {
            RefreshSprite();
            if (carrying)
                ApplyWalkBoxOffset();
            return;
        }

        StartCoroutine(TakeOffThenFly());
    }

    void RefreshSprite()
    {
        if (animatingLanding)
            return;
        if (outOfBattery)
            SetSprite(damagedSprite);
        else if (stoppedByPlayer)
            SetSprite(selectedSprite);
        else if (IsGroundedStop())
            SetGroundedSprite();
        else if (IsIdling())
        {
            if (idleSprites != null && idleSprites.Length > 0)
                SetSprite(idleSprites[idleFrame % idleSprites.Length]);
            else
                SetSprite(idleSprite);
        }
        else if (waiting)
            SetSprite(rechargingSprite);
        else if (walkSprites != null && walkSprites.Length > 0)
        {
            SetSprite(walkSprites[walkFrame % walkSprites.Length]);
            ApplyWalkBoxOffset();
        }
        else if (carrying)
            SetSprite(carryingSprite);
        else
            SetSprite(movingSprite);
    }

    void RefreshBattery()
    {
        if (batteryFill == null || droneConfig.batteryCapacity <= 0f)
            return;

        float fraction = Mathf.Clamp01(battery / droneConfig.batteryCapacity);
        Vector3 scale = batteryFill.localScale;
        scale.x = batteryFullWidth * fraction;
        batteryFill.localScale = scale;
    }

    float OutboundSpeed()
    {
        CityController[] cities = FindObjectsOfType<CityController>();
        foreach (CityController city in cities)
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

    void OnDestroy()
    {
        if (chargingAt != null)
            chargingAt.SetOccupied(false);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (crashing || outOfBattery)
            return;

        DroneController otherDrone = other.GetComponent<DroneController>();
        if (otherDrone == null || otherDrone == this || otherDrone.Crashing || otherDrone.OutOfBattery)
            return;

        Collider2D mine = GetComponent<Collider2D>();
        ColliderDistance2D gap = mine.Distance(other);
        if (!gap.isOverlapped)
            return;

        DroneManager.Instance.Crash(this, otherDrone);
    }

    public IEnumerator PlayCrashAnimation()
    {
        MarkCrashing();
        waiting = false;
        waitingForStock = false;
        stoppedByPlayer = false;
        route = null;

        if (droneBox != null)
            droneBox.SetActive(false);
        if (batteryFill != null)
        {
            Transform root = batteryFill.parent != null ? batteryFill.parent : batteryFill;
            root.gameObject.SetActive(false);
        }

        if (chargingAt != null)
        {
            chargingAt.SetOccupied(false);
            chargingAt = null;
        }

        Collider2D[] colliders = GetComponentsInChildren<Collider2D>();
        for (int i = 0; i < colliders.Length; i++)
            colliders[i].enabled = false;

        if (crashSprites == null || crashSprites.Length == 0)
        {
            SetSprite(damagedSprite);
            yield return new WaitForSeconds(crashDuration);
            yield break;
        }

        float t = 0f;
        while (t < crashDuration)
        {
            t += Time.deltaTime;
            int frame = Mathf.Min(
                crashSprites.Length - 1,
                Mathf.FloorToInt((t / crashDuration) * crashSprites.Length));
            SetSprite(crashSprites[frame]);
            yield return null;
        }
    }

    public void MarkCrashing()
    {
        crashing = true;
    }

    public bool BlocksClick(Vector3 world)
    {
        if (outOfBattery || crashing || animatingLanding)
            return false;
        return HitsBody(world);
    }

    public bool HandleClick(Vector3 world)
    {
        if (outOfBattery || crashing || animatingLanding || !HitsBody(world))
            return false;

        ToggleStop();
        return true;
    }

    public void ToggleStop()
    {
        if (outOfBattery || crashing || animatingLanding)
            return;

        stoppedByPlayer = !stoppedByPlayer;

        if (stoppedByPlayer)
            AudioManager.StopDrone();
        else
            AudioManager.StartDrone();

        body.WakeUp();
        RefreshSprite();
    }

    bool HitsBody(Vector3 world)
    {
        return Vector2.Distance(world, transform.position) <= 0.71f;
    }
}