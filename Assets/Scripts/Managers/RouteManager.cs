using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class RouteManager : MonoBehaviour
{

    public Sprite beaconSprite;

    readonly List<RouteData> routes = new List<RouteData>();
    readonly List<LineRenderer> lines = new List<LineRenderer>();
    readonly List<Transform[]> waypointViews = new List<Transform[]>();

    LineRenderer preview;
    readonly List<Vector3> draftPoints = new List<Vector3>();
    readonly List<bool> draftRecharge = new List<bool>();
    ProductionController draftOrigin;
    bool building;

    int selected = -1;
    int dragRoute = -1;
    int dragPoint = -1;
    Vector3 dragStart;
    Material lineMaterial;
    LayerMask restrictedMask;

    public static RouteManager Instance { get; private set; }

    void Awake()
    {
        Instance = this;
        restrictedMask = LayerMask.GetMask("Restricted");
        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");
        lineMaterial = new Material(shader);

        preview = CreateLine("RoutePreview");
        preview.gameObject.SetActive(false);
    }

    void Update()
    {
        if (!MatchOpen())
            return;

        if (InterfaceManager.Instance != null && InterfaceManager.Instance.MenuOpen)
            return;

        Vector3 world = MouseWorld();

        if (dragRoute >= 0)
        {
            routes[dragRoute].points[dragPoint] = world;
            waypointViews[dragRoute][dragPoint].position = world;
            //ApplyLine(lines[dragRoute], routes[dragRoute].points, Color.yellow);
            bool valid = IsRouteValid(routes[dragRoute].points, routes[dragRoute].recharges);
            Color color = valid ? Color.yellow : new Color(1f, 0.15f, 0.15f);
            ApplyLine(lines[dragRoute], routes[dragRoute].points, color);
            if (Input.GetMouseButtonUp(0))
                FinishDrag();
            return;
        }

        bool overUi = PointerOverUi();
        if (!overUi && Input.GetMouseButtonDown(0))
            OnLeftClick(world);
        if (!overUi && Input.GetMouseButtonDown(1))
            OnRightClick();

        if (Input.GetKeyDown(KeyCode.Delete))
            DeleteSelected();

        if (building)
            UpdatePreview(world);
        else
            preview.gameObject.SetActive(false);

        RepaintRoutes();
    }

    void OnLeftClick(Vector3 world)
    {
        if (ClickHitsDrone(world))
        {
            selected = -1;
            return;
        }

        int routeIndex;
        int pointIndex;
        if (!building && FindWaypoint(world, out routeIndex, out pointIndex))
        {
            selected = routeIndex;
            dragRoute = routeIndex;
            dragPoint = pointIndex;
            dragStart = routes[routeIndex].points[pointIndex];
            return;
        }

        if (!building)
        {
            int near = FindRouteNear(world);
            if (near >= 0 && FindProduction(world) == null)
            {
                selected = near;
                return;
            }

            ProductionController production = FindProduction(world);
            if (production != null)
            {
                selected = -1;
                StartDraft(production, world);
                return;
            }

            selected = -1;
            return;
        }

        if (FindProduction(world) != null)
            return;

        if (Vector3.Distance(world, draftPoints[draftPoints.Count - 1]) < 0.2f)
            return;

        //sols es pinten las balises si son valides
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

        draftPoints.RemoveAt(draftPoints.Count - 1);
        draftRecharge.RemoveAt(draftRecharge.Count - 1);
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
            Debug.Log("Ruta no vàlida");
            AudioManager.Error();
            return;
        }

        if (!DroneManager.Instance.TryAssign())
        {
            RemoveLastDraftPoint();
            Debug.Log("No hi ha dron lliure");
            AudioManager.Error();
            return;
        }

        RouteData data = new RouteData();
        data.origin = draftOrigin;
        data.destination = city;
        data.points.AddRange(draftPoints);
        data.recharges.AddRange(draftRecharge);

        DroneConfig config = GameManager.Instance.levelConfig.droneConfig;
        data.drone = DroneManager.Instance.Spawn(data, config);

        routes.Add(data);
        lines.Add(CreateLine("Route" + routes.Count));
        waypointViews.Add(CreateWaypoints(routes.Count - 1));
        AudioManager.Route();
        ClearDraft();
    }

    void TryAddDraftPoint(Vector3 position, bool recharge)
    {
        draftPoints.Add(position);
        draftRecharge.Add(recharge);

        if (!IsRouteValid(draftPoints, draftRecharge))
        {
            RemoveLastDraftPoint();
            Debug.Log("Ruta no vàlida");
            AudioManager.Error();
            return;
        }

        AudioManager.Point();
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

        AudioManager.Delete();

        if (routes[selected].drone != null)
            Destroy(routes[selected].drone.gameObject);

        Destroy(lines[selected].gameObject);
        routes.RemoveAt(selected);
        lines.RemoveAt(selected);
        waypointViews.RemoveAt(selected);
        DroneManager.Instance.Release();
        selected = -1;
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
            waypointViews.RemoveAt(i);

            if (selected == i)
                selected = -1;
            else if (selected > i)
                selected--;

            if (dragRoute == i)
                dragRoute = -1;
            else if (dragRoute > i)
                dragRoute--;

            return;
        }
    }

    void FinishDrag()
    {
        RouteData data = routes[dragRoute];
        if (!IsRouteValid(data.points, data.recharges))
        {
            data.points[dragPoint] = dragStart;
            waypointViews[dragRoute][dragPoint].position = dragStart;
            AudioManager.Error();
        }

        dragRoute = -1;
        dragPoint = -1;
    }

    void UpdatePreview(Vector3 world)
    {
        List<Vector3> show = new List<Vector3>(draftPoints);
        List<bool> flags = new List<bool>(draftRecharge);
        Vector3 extra = world;
        bool recharge = false;

        RechargeController station = FindStation(world);
        if (station != null)
        {
            extra = station.transform.position;
            recharge = true;
        }

        if (Vector3.Distance(extra, show[show.Count - 1]) > 0.05f)
        {
            show.Add(extra);
            flags.Add(recharge);
        }

        preview.gameObject.SetActive(true);
        Color color = IsRouteValid(show, flags)
            ? new Color(1f, 1f, 1f, 0.45f)
            : new Color(1f, 0.15f, 0.15f, 0.45f); 
        ApplyLine(preview, show, color);
    }

    void RepaintRoutes()
    {
        for (int i = 0; i < lines.Count; i++)
        {
            Color color = i == selected ? Color.yellow : Color.white;
            ApplyLine(lines[i], routes[i].points, color);
        }
    }

    Transform[] CreateWaypoints(int routeIndex)
    {
        RouteData data = routes[routeIndex];
        Transform[] views = new Transform[data.points.Count];
        for (int i = 1; i < data.points.Count - 1; i++)
        {
            if (data.recharges[i])
                continue;

            GameObject go = new GameObject("Waypoint");
            go.transform.SetParent(lines[routeIndex].transform);
            go.transform.position = data.points[i];
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = beaconSprite;
            renderer.sortingLayerName = "Routes";
            renderer.sortingOrder = 1;
            go.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
            views[i] = go.transform;
        }

        return views;
    }

    bool FindWaypoint(Vector3 world, out int routeIndex, out int pointIndex)
    {
        routeIndex = -1;
        pointIndex = -1;
        float best = 0.4f;

        for (int r = 0; r < routes.Count; r++)
        {
            RouteData data = routes[r];
            for (int i = 1; i < data.points.Count - 1; i++)
            {
                if (data.recharges[i])
                    continue;

                float distance = Distance(world, data.points[i]);
                if (distance < best)
                {
                    best = distance;
                    routeIndex = r;
                    pointIndex = i;
                }
            }
        }

        return routeIndex >= 0;
    }

    LineRenderer CreateLine(string objectName)
    {
        GameObject go = new GameObject(objectName);
        go.transform.SetParent(transform);
        LineRenderer line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.material = lineMaterial;
        line.startWidth = 0.12f;
        line.endWidth = 0.12f;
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

        List<Vector3> backPoints = new List<Vector3>(points);
        List<bool> backFlags = new List<bool>(recharges);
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
        DroneConfig droneConfig = GameManager.Instance.levelConfig.droneConfig;

        float battery = droneConfig.batteryCapacity;
        for (int i = 0; i < points.Count - 1; i++)
        {
            float cost = Distance(points[i], points[i + 1]) * droneConfig.batteryCostPerUnit;
            battery -= cost;
            if (battery < 0f)
                return false;
            if (recharges[i + 1])
                battery = droneConfig.batteryCapacity;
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
                if (DistanceToSegment(point, points[i], points[i + 1]) <= 0.25f)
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
        foreach (Collider2D hit in hits)
        {
            T component = hit.GetComponent<T>();
            if (component != null)
                return component;
        }

        return null;
    }
    bool ClickHitsDrone(Vector3 world)
    {
        DroneController[] drones = FindObjectsOfType<DroneController>();
        for (int i = 0; i < drones.Length; i++)
        {
            if (drones[i].BlocksClick(world))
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