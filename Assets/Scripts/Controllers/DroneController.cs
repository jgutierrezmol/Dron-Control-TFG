using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DroneController : MonoBehaviour
{

    static readonly List<DroneController> gameDrones = new List<DroneController>();

    public static IReadOnlyList<DroneController> GameDrones => gameDrones;

    // Begin hi copia el DroneConfig del nivell. No és del prefab.
    public DroneConfig DroneConfig { get; private set; }

    [SerializeField] Transform batteryFill;
    [SerializeField] GameObject droneBox;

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

    [SerializeField] Sprite[] crashSprites;
    [SerializeField] float crashDuration = 0.8f;
    [SerializeField] Sprite[] walkSprites;
    [SerializeField] float walkFrameSeconds = 0.12f;
    [SerializeField] Vector3[] walkBoxOffsets;
    [SerializeField] Sprite[] idleSprites;
    [SerializeField] float idleFrameSeconds = 0.15f;
    [SerializeField] Sprite[] landingSprites;
    [SerializeField] float landingFrameSeconds = 0.05f;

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
    
    bool crashing;
    bool moveSoundOn;
    bool waitSoundOn;
    bool takeoffAnim;
    bool waitTakeoffSound;
    bool keepFlySound;
    Coroutine takeoffAudioRoutine;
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

    public void Begin(RouteData data, DroneConfig config)
    {
        DroneConfig = config;
        route = data;
        index = 0;
        direction = 1;
        battery = DroneConfig.BatteryCapacity;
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
        if (route.origin.Stock > 0 && route.origin.TryTake())
        {
            SetGroundedSprite();
            StartWait(WaitKind.Load);
        }
        else
            BeginWaitForStock();
        RefreshBattery();
    }

    void Update()
    {
        UpdateMoveSound();
        UpdateWaitSound();

        if (route == null || crashing)
            return;

        if (animatingLanding)
        {
            RefreshBattery();
            return;
        }

        if (waitingForStock && !stoppedByPlayer)
        {
            if (route.origin.Stock > 0)
            {
                waitingForStock = false;
                StartCoroutine(LandThenProduction());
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

    void OnEnable()
    {
        gameDrones.Add(this);
        InterfaceManager.Instance.RefreshFleet();
    }

    void OnDisable()
    {
        gameDrones.Remove(this);
        if (InterfaceManager.Instance == null)
            return;
        InterfaceManager.Instance.RefreshFleet();
    }

    bool IsFlying()
    {
        return !waiting && !waitingForStock && !stoppedByPlayer && !outOfBattery && !crashing && !animatingLanding;
    }

    void UpdateMoveSound()
    {
        bool moving = WantsMoveSound();
        if (moving == moveSoundOn)
            return;

        moveSoundOn = moving;
        if (moving)
            AudioManager.BeginMove();
        else
            AudioManager.EndMove();
    }

    void UpdateWaitSound()
    {
        bool waiting = route != null && stoppedByPlayer && !outOfBattery && !crashing && Time.timeScale > 0f;
        if (waiting == waitSoundOn)
            return;

        waitSoundOn = waiting;
        if (waiting)
            AudioManager.BeginWait();
        else
            AudioManager.EndWait();
    }

    bool WantsMoveSound()
    {
        if (route == null || waitTakeoffSound || stoppedByPlayer || outOfBattery || crashing || Time.timeScale <= 0f)
            return false;
        if (keepFlySound || takeoffAnim)
            return true;
        return IsFlying();
    }

    void PlayPadLanding()
    {
        CancelTakeoffAudio();
        keepFlySound = false;
        takeoffAnim = false;
        if (moveSoundOn)
        {
            moveSoundOn = false;
            AudioManager.EndMove();
        }
        AudioManager.Landing();
    }

    void BeginTakeoffAudio()
    {
        if (takeoffAudioRoutine != null)
        {
            StopCoroutine(takeoffAudioRoutine);
            takeoffAudioRoutine = null;
        }

        waitTakeoffSound = true;
        AudioManager.TakeOff();
        float duration = AudioManager.TakeOffDuration();
        if (duration <= 0f)
        {
            waitTakeoffSound = false;
            return;
        }

        takeoffAudioRoutine = StartCoroutine(FinishTakeoffAudio(duration));
    }

    IEnumerator FinishTakeoffAudio(float duration)
    {
        yield return new WaitForSeconds(duration);
        takeoffAudioRoutine = null;
        waitTakeoffSound = false;
        UpdateMoveSound();
    }

    void CancelTakeoffAudio()
    {
        if (takeoffAudioRoutine == null)
            return;

        StopCoroutine(takeoffAudioRoutine);
        takeoffAudioRoutine = null;
        waitTakeoffSound = false;
    }

    bool IsIdling()
    {
        if (outOfBattery || crashing || animatingLanding)
            return false;
        if (stoppedByPlayer)
            return true;
        if (waitingForStock)
            return true;
        return waiting && waitKind == WaitKind.Recharge;
    }

    bool IsGroundedStop()
    {
        if (animatingLanding || crashing || outOfBattery)
            return false;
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
        else if (idleSprites != null && idleSprites.Length > 0)
            SetSprite(idleSprites[0]);
    }

    void AdvanceWalkAnimation()
    {
        if (walkSprites == null || walkSprites.Length == 0)
            return;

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
            return;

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
            battery -= distance * DroneConfig.BatteryCostPerUnit;
            Arrive(next);
        }
        else
        {
            Vector3 move = ((target - current).normalized) * step;
            move.z = 0f;
            body.MovePosition(current + move);
            battery -= step * DroneConfig.BatteryCostPerUnit;
        }

        if (battery < 0f)
            FailOutOfBattery();
    }

    void FailOutOfBattery()
    {
        if (outOfBattery || crashing)
            return;

        outOfBattery = true;
        InterfaceManager.Instance.RefreshFleet();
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
            keepFlySound = true;
            StartWait(WaitKind.Recharge);
        }
    }

    IEnumerator LandThenProduction()
    {
        if (route.origin.Stock <= 0)
        {
            BeginWaitForStock();
            yield break;
        }

        PlayPadLanding();
        yield return PlayLandingSequence(false);

        if (!route.origin.TryTake())
        {
            BeginWaitForStock();
            yield break;
        }

        StartWait(WaitKind.Load);
    }

    IEnumerator LandThenWait(WaitKind kind)
    {
        PlayPadLanding();
        yield return PlayLandingSequence(false);
        StartWait(kind);
    }

    IEnumerator PlayLandingSequence(bool takeOff)
    {
        if (landingSprites == null || landingSprites.Length == 0)
            yield break;

        animatingLanding = true;
        takeoffAnim = takeOff;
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
        takeoffAnim = false;
    }

    IEnumerator TakeOffThenFly()
    {
        BeginTakeoffAudio();
        yield return PlayLandingSequence(true);
        RefreshSprite();
        if (carrying)
            ApplyWalkBoxOffset();
        UpdateMoveSound();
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

    void BeginWaitForStock()
    {
        waitingForStock = true;
        keepFlySound = true;
        RefreshSprite();
        UpdateMoveSound();
    }

    void StartWait(WaitKind kind)
    {
        waitKind = kind;
        waiting = true;
        waitTimer = kind == WaitKind.Recharge
            ? DroneConfig.RechargeSeconds
            : DroneConfig.LoadUnloadSeconds;

        if (kind == WaitKind.Load)
        {
            carrying = true;
            cargo = route.origin.Resource;
            ShowBox(true);
        }
        else if (kind == WaitKind.Unload)
        {
            if (carrying)
                route.destination.Receive(cargo);
            carrying = false;
            ShowBox(false);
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
        battery = DroneConfig.BatteryCapacity;

        if (done == WaitKind.Load)
            speed = OutboundSpeed();
        else if (done == WaitKind.Unload)
            speed = DroneConfig.Speed;

        waitKind = WaitKind.None;

        if (done == WaitKind.Recharge)
        {
            keepFlySound = false;
            RefreshSprite();
            if (carrying)
                ApplyWalkBoxOffset();
            UpdateMoveSound();
            return;
        }

        StartCoroutine(TakeOffThenFly());
    }

    void RefreshSprite()
    {
        if (animatingLanding || outOfBattery || crashing)
            return;
        if (IsIdling())
        {
            if (idleSprites != null && idleSprites.Length > 0)
                SetSprite(idleSprites[idleFrame % idleSprites.Length]);
        }
        else if (IsGroundedStop())
            SetGroundedSprite();
        else if (walkSprites != null && walkSprites.Length > 0)
        {
            SetSprite(walkSprites[walkFrame % walkSprites.Length]);
            ApplyWalkBoxOffset();
        }
    }

    void RefreshBattery()
    {
        if (batteryFill == null || DroneConfig.BatteryCapacity <= 0f)
            return;

        float fraction = Mathf.Clamp01(battery / DroneConfig.BatteryCapacity);
        Vector3 scale = batteryFill.localScale;
        scale.x = batteryFullWidth * fraction;
        batteryFill.localScale = scale;
    }

    float OutboundSpeed()
    {
        foreach (CityController city in CityController.GameCities)
        {
            if (city != route.destination && route.destination.Level < city.Level)
                return DroneConfig.Speed * DroneConfig.DeliverySpeedBonus;
        }

        return DroneConfig.Speed;
    }

    void SetSprite(Sprite sprite)
    {
        spriteRenderer.sprite = sprite;
    }

    void OnDestroy()
    {
        CancelTakeoffAudio();
        if (moveSoundOn)
        {
            moveSoundOn = false;
            AudioManager.EndMove();
        }
        if (waitSoundOn)
        {
            waitSoundOn = false;
            AudioManager.EndWait();
        }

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


        if (InSafeZone(this) || InSafeZone(otherDrone))
            return;
        else { 
            Collider2D mine = GetComponent<Collider2D>();
            ColliderDistance2D gap = mine.Distance(other);
            if (!gap.isOverlapped)
            {
                if (GetInstanceID() < otherDrone.GetInstanceID())
                    AudioManager.BeginAlarm();
                return;
            }
        }

        if (GetInstanceID() < otherDrone.GetInstanceID())
            AudioManager.EndAlarm();

        DroneManager.Instance.Crash(this, otherDrone);
    }

    bool InSafeZone(DroneController drone)
    {
        Collider2D[] hits = Physics2D.OverlapPointAll(drone.transform.position);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].GetComponent<CityController>() != null)
                return true;
            if (hits[i].GetComponent<ProductionController>() != null)
                return true;
        }
        return false;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (crashing || outOfBattery)
            return;

        DroneController otherDrone = other.GetComponent<DroneController>();
        if (otherDrone == null || otherDrone == this)
            return;

        Collider2D mine = GetComponent<Collider2D>();
        if (mine.Distance(other).isOverlapped)
            return;

        if (GetInstanceID() < otherDrone.GetInstanceID())
            AudioManager.EndAlarm();
    }

    public IEnumerator PlayCrashAnimation()
    {
        MarkCrashing();
        waiting = false;
        waitingForStock = false;
        stoppedByPlayer = false;
        InterfaceManager.Instance.RefreshFleet();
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
        body.WakeUp();
        RefreshSprite();
        UpdateMoveSound();
        UpdateWaitSound();
        InterfaceManager.Instance.RefreshFleet();
    }

    bool HitsBody(Vector3 world)
    {
        return GetComponent<Collider2D>().OverlapPoint(world);
    }
}