using System.Collections.Generic;
using UnityEngine;

public class RouteData
{
    public ProductionMarker origin;
    public CityMarker destination;
    public List<Vector3> points = new List<Vector3>();
    public List<bool> recharges = new List<bool>();
    public DroneController drone;
}