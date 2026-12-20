using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class RouteManager : MonoBehaviour
{

    [SerializeField] float lineWidth = 0.12f;
    [SerializeField] float routePickRadius = 0.25f;
    [SerializeField] Material lineMaterial;

    readonly List<RouteData> routes = new List<RouteData>();
    readonly List<LineRenderer> lines = new List<LineRenderer>();

    LineRenderer preview;
    readonly List<Vector3> draftPoints = new List<Vector3>();
    readonly List<bool> draftRecharge = new List<bool>();
    ProductionController draftOrigin;
    bool building;

    int selected = -1;
    LayerMask restrictedMask;

    public static RouteManager Instance { get; private set; }

    void Awake()
    {
        Instance = this;
        restrictedMask = LayerMask.GetMask("Restricted");
        preview = CreateLine("RoutePreview");
        preview.gameObject.SetActive(false);
    }

    void Update()
    {
        if (!MatchOpen())
            return;

        if (InterfaceManager.Instance != null && (InterfaceManager.Instance.MenuOpen || InterfaceManager.Instance.IntroOpen))
            return;

        Vector3 world = MouseWorld();

        bool overUi = PointerOverUi();
        if (!overUi && Input.GetMouseButtonDown(0))
            OnLeftClick(world);
        if (!overUi && Input.GetMouseButtonDown(1))
            OnRightClick();

        if (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Backspace))
            DeleteSelected();

        if (building)
            UpdatePreview(world);
    }

    void OnLeftClick(Vector3 world)
    {
        if (ClickDrone(world))
        {
            selected = -1;
            RepaintRoutes();
            return;
        }

        if (!building)
        {
            int near = FindRouteNear(world);
            if (near >= 0 && FindProduction(world) == null)
            {
                selected = near;
                RepaintRoutes();
                return;
            }

            ProductionController production = FindProduction(world);
            if (production != null)
            {
                selected = -1;
                if (DroneManager.Instance.Available <= 0)
                {
                    AudioManager.Instance.Error();
                    RepaintRoutes();
                    return;
                }

                StartDraft(production, world);
                RepaintRoutes();
                return;
            }

            selected = -1;
            RepaintRoutes();
            return;
        }

        if (FindProduction(world) != null)
            return;

        RechargeController station = FindStation(world);
        if (station != null)
        {
            TryAddDraftPoint(station.transform.position, true);
            return;
        }
        CityController city = FindCity(world);
        if (city != null)
        {
            TryConfirm(city, world);
            return;
        }
        TryAddDraftPoint(world, false);
    }

    void OnRightClick()
    {
        if (!building)
            return;

        if (draftPoints.Count <= 1)
        {
            ClearDraft();
            return;
        }

        RemoveLastDraftPoint();
    }

    void StartDraft(ProductionController production, Vector3 world)
    { 
        ClearDraft();
        selected = -1;
        building = true;
        draftOrigin = production;
        draftPoints.Add(world);
        draftRecharge.Add(false); 
    }

    void TryConfirm(CityController city, Vector3 world)
    {
        draftPoints.Add(world);
        draftRecharge.Add(false);

        if (!IsRouteValid(draftPoints, draftRecharge))
        {
            RemoveLastDraftPoint();
            AudioManager.Instance.Error();
            return;
        }
             

        var data = new RouteData();
        data.origin = draftOrigin;
        data.destination = city;
        data.points.AddRange(draftPoints);
        data.recharges.AddRange(draftRecharge);

        DroneConfig config = GameManager.Instance.LevelConfig.DroneConfig;
        if (DroneManager.Instance.Assign(data, config) == null)
        {
            RemoveLastDraftPoint();
            AudioManager.Instance.Error();
            return;
        }

        routes.Add(data);
        lines.Add(CreateLine("Route" + routes.Count));
        AudioManager.Instance.Route();
        ClearDraft();
        RepaintRoutes();
    }

    void TryAddDraftPoint(Vector3 position, bool recharge)
    {
        draftPoints.Add(position);
        draftRecharge.Add(recharge);

        if (!IsRouteValid(draftPoints, draftRecharge))
        {
            RemoveLastDraftPoint();
            AudioManager.Instance.Error();
            return;
        }

        AudioManager.Instance.Point();
    }

    void RemoveLastDraftPoint()
    {
        draftPoints.RemoveAt(draftPoints.Count - 1);
        draftRecharge.RemoveAt(draftRecharge.Count - 1);
    }

    void ClearDraft()
    {
        building = false;
        draftOrigin = null;
        draftPoints.Clear();
        draftRecharge.Clear();
        preview.gameObject.SetActive(false);
    }

    void DeleteSelected()
    {
        if (building || selected < 0 || selected >= routes.Count)
            return;

        AudioManager.Instance.Delete();

        if (routes[selected].drone != null)
            Destroy(routes[selected].drone.gameObject);

        Destroy(lines[selected].gameObject);
        routes.RemoveAt(selected);
        lines.RemoveAt(selected);
        DroneManager.Instance.Release();
        selected = -1;
        RepaintRoutes();
    }

    public void RemoveRouteOf(DroneController drone)
    {
        for (int i = 0; i < routes.Count; i++)
        {
            if (routes[i].drone != drone)
                continue;

            Destroy(lines[i].gameObject);
            routes.RemoveAt(i);
            lines.RemoveAt(i);

            if (selected == i)
                selected = -1;
            else if (selected > i)
                selected--;

            RepaintRoutes();
            return;
        }
    }

    void UpdatePreview(Vector3 world)
    {
        var show = new List<Vector3>(draftPoints);
        var flags = new List<bool>(draftRecharge);
        Vector3 extra = world;
        bool recharge = false;

        RechargeController station = FindStation(world);
        if (station != null)
        {
            extra = station.transform.position;
            recharge = true;
        }

        show.Add(extra);
        flags.Add(recharge);

        preview.gameObject.SetActive(true);
        var color = IsRouteValid(show, flags)
            ? new Color(1f, 1f, 1f, 0.45f)
            : new Color(1f, 0.15f, 0.15f, 0.45f); 
        ApplyLine(preview, show, color);
    }

    void RepaintRoutes()
    {
        for (int i = 0; i < lines.Count; i++)
        {
            var color = i == selected ? Color.yellow : Color.white;
            ApplyLine(lines[i], routes[i].points, color);
        }
    }

    LineRenderer CreateLine(string objectName)
    {
        var go = new GameObject(objectName);
        go.transform.SetParent(transform);
        var line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.sharedMaterial = lineMaterial;
        line.startWidth = lineWidth;
        line.endWidth = lineWidth;
        line.numCapVertices = 4;
        line.sortingLayerName = "Routes";
        line.sortingOrder = 0;
        line.positionCount = 0;
        return line;
    }

    void ApplyLine(LineRenderer line, List<Vector3> points, Color color)
    {
        line.positionCount = points.Count;
        for (int i = 0; i < points.Count; i++)
            line.SetPosition(i, points[i]);
        line.startColor = color;
        line.endColor = color;
    }

    bool IsRouteValid(List<Vector3> points, List<bool> recharges)
    {
        if (points.Count < 2)
            return false;
        if (!GeometryOk(points))
            return false;
        if (!BatteryOk(points, recharges))
            return false;

        var backPoints = new List<Vector3>(points);
        var backFlags = new List<bool>(recharges);
        backPoints.Reverse();
        backFlags.Reverse();
        return BatteryOk(backPoints, backFlags);
    }

    bool GeometryOk(List<Vector3> points)
    {
        for (int i = 0; i < points.Count - 1; i++)
        {
            RaycastHit2D hit = Physics2D.Linecast(points[i], points[i + 1], restrictedMask);
            if (hit.collider != null)
                return false;
        }

        return true;
    }

    bool BatteryOk(List<Vector3> points, List<bool> recharges)
    {
        DroneConfig droneConfig = GameManager.Instance.LevelConfig.DroneConfig;

        float battery = droneConfig.BatteryCapacity;
        for (int i = 0; i < points.Count - 1; i++)
        {
            float cost = Distance(points[i], points[i + 1]) * droneConfig.BatteryCostPerUnit;
            battery -= cost;
            if (battery < 0f)
                return false;
            if (recharges[i + 1])
                battery = droneConfig.BatteryCapacity;
        }

        return true;
    }

    int FindRouteNear(Vector3 world)
    {
        Vector2 point = world;
        for (int r = 0; r < routes.Count; r++)
        {
            List<Vector3> points = routes[r].points;
            for (int i = 0; i < points.Count - 1; i++)
            {
                if (DistanceToSegment(point, points[i], points[i + 1]) <= routePickRadius)
                    return r;
            }
        }

        return -1;
    }

    float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float length = ab.sqrMagnitude;
        if (length <= 0.0001f)
            return Vector2.Distance(point, a);
        float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / length);
        return Vector2.Distance(point, a + ab * t);
    }

    float Distance(Vector3 a, Vector3 b)
    {
        a.z = 0f;
        b.z = 0f;
        return Vector3.Distance(a, b);
    }

    ProductionController FindProduction(Vector3 world) { return Overlap<ProductionController>(world); }
    CityController FindCity(Vector3 world) { return Overlap<CityController>(world); }
    RechargeController FindStation(Vector3 world) { return Overlap<RechargeController>(world); }

    T Overlap<T>(Vector3 world) where T : Component
    {
        Collider2D[] hits = Physics2D.OverlapPointAll(world);
        foreach (var hit in hits)
        {
            var component = hit.GetComponentInParent<T>();
            if (component != null)
                return component;
        }

        return null;
    }
    bool ClickDrone(Vector3 world)
    {
        for (int i = 0; i < DroneManager.Instance.Drones.Count; i++)
        {
            if (DroneManager.Instance.Drones[i].HandleClick(world))
                return true;
        }

        return false;
    }

    Vector3 MouseWorld()
    {
        Vector3 screen = Input.mousePosition;
        screen.z = -Camera.main.transform.position.z;
        Vector3 world = Camera.main.ScreenToWorldPoint(screen);
        world.z = 0f;
        return world;
    }

    bool PointerOverUi()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    bool MatchOpen()
    { 
        MatchState state = GameManager.Instance.State; 
        return state == MatchState.Playing || state == MatchState.Paused;
    }

    public bool CancelDraft()
    {
        if (!building)
            return false;
        ClearDraft();
        return true;
    }
}